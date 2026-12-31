using System.Linq;
using Content.Server.Botany;
using Content.Server.Botany.Components;
using Content.Server.Botany.Systems;
using Content.Shared.EntityEffects;
using Content.Shared.EntityEffects.Effects;
using Content.Shared.EntityEffects.Effects.PlantMetabolism;
using Content.Shared.Random;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;


namespace Content.Server._Siberia.Botany;

/// <summary>
/// Нестабильность как поле: per-species набор/сетпоинт + опыление соседей + уход.
/// soft = симметричный относительный дрейф (без возврата к центру).
/// hard = вид/трейты на высоких порогах. Стоки вечны за счёт регрессии к базе.
/// </summary>
public sealed class InstabilitySystem : EntitySystem
{
    private static readonly ProtoId<RandomPlantMutationListPrototype> MutationList = "RandomPlantMutations";

    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private PlantHolderSystem _plantHolder = default!;
    [Dependency] private SharedTransformSystem _xform = default!;

    // === Тюнинг ===
    private const float Cycle = 15f;             // сек между проверками
    private const float NeighborRange = 1.5f;    // радиус соседей (включая диагональ)
    private const float DiffusionRate = 0.1f;    // опыление: 1/10 разницы к среднему соседей
    private const float Regression = 0.15f;      // возврат к сетпоинту вида; держи > DiffusionRate
    private const float ComfortDecay = 0.3f;     // снижение от ухода за цикл
    private const float BaselineSeverity = 1f;   // базовый soft-дрейф всегда
    private const float StableBelow = 20f;
    private const float SeverityScale = 0.25f;
    private const float SoftStrongAt = 40f;
    private const float MaxSeverity = 25f;
    private const float HardSpeciesAt = 60f;
    private const float HardTraitAt = 80f;
    private const float MutagenGain = 5f;        // усиление роста от мутагена (только плюс)
    private const float DriftStepFraction = 0.1f;// шаг дрейфа = 10% от текущего

    private readonly List<RandomPlantMutation> _soft = new();
    private readonly List<RandomPlantMutation> _species = new();
    private readonly List<RandomPlantMutation> _hard = new();
    private float _acc;

    public static string InstabilityColor(float inst)
        => inst < StableBelow ? "gray" : inst < HardSpeciesAt ? "yellow" : "red";

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ExecuteEntityEffectEvent<PlantAdjustMutationLevel>>(OnAdjustMutationLevel);

        foreach (var m in _proto.Index(MutationList).mutations)
        {
            if (m.Effect is PlantChangeStat pcs && pcs.MinValue < pcs.MaxValue)
                _soft.Add(m);
            else if (m.Effect is PlantSpeciesChange)
                _species.Add(m);
            else
                _hard.Add(m);
        }
    }

    // Мутаген (+) и стабилизатор (−) через один эффект; знак разделяет множитель.
    private void OnAdjustMutationLevel(ref ExecuteEntityEffectEvent<PlantAdjustMutationLevel> args)
    {
        var uid = args.Args.TargetEntity;
        if (!TryComp<PlantHolderComponent>(uid, out var comp)
            || comp.Seed == null || comp.Dead || comp.Seed.Immutable)
            return;

        _plantHolder.EnsureUniqueSeed(uid, comp);
        var mult = args.Effect.Amount >= 0f ? comp.MutationMod * MutagenGain : comp.MutationMod;
        comp.Seed.Instability = Math.Clamp(
            comp.Seed.Instability + args.Effect.Amount * mult, 0f, 100f);
    }

    public override void Update(float frameTime)
    {
        _acc += frameTime;
        if (_acc < Cycle)
            return;
        _acc -= Cycle;

        // Снимок живых грядок (позиция + нестабильность) для Jacobi-диффузии.
        var trays = new List<(EntityUid Uid, PlantHolderComponent Comp, MapCoordinates Pos, float Inst)>();
        var q = EntityQueryEnumerator<PlantHolderComponent>();
        while (q.MoveNext(out var uid, out var comp))
        {
            if (comp.Seed == null || comp.Dead || comp.Seed.Immutable)
                continue;
            trays.Add((uid, comp, _xform.GetMapCoordinates(uid), comp.Seed.Instability));
        }

        foreach (var (uid, comp, pos, _) in trays)
        {
            _plantHolder.EnsureUniqueSeed(uid, comp);
            var seed = comp.Seed!;

            // 1) Опыление: релаксация к среднему нестабильности соседей (по снимку).
            var sum = 0f;
            var count = 0;
            foreach (var (oUid, _, oPos, oInst) in trays)
            {
                if (oUid == uid || oPos.MapId != pos.MapId)
                    continue;
                var d = (oPos.Position - pos.Position).Length();
                if (d <= 0.01f || d > NeighborRange)
                    continue;
                sum += oInst;
                count++;
            }
            if (count > 0)
                seed.Instability += (sum / count - seed.Instability) * DiffusionRate;

            // 2) Уход: стресс разгоняет набор, комфорт затухает.
            var stress = 0;
            if (comp.WaterLevel < 10f) stress++;
            if (comp.NutritionLevel < 5f) stress++;
            if (comp.PestLevel > seed.PestTolerance) stress++;
            if (comp.WeedLevel > seed.WeedTolerance) stress++;
            if (comp.Health < seed.Endurance * 0.5f) stress++;
            var creep = seed.InstabilityGain * (1f + 0.5f * stress);
            var decay = ComfortDecay * Math.Max(0, 3 - stress);
            seed.Instability += creep - decay;

            // 3) Регрессия к сетпоинту вида (вечный сток/источник).
            seed.Instability += (seed.BaseInstability - seed.Instability) * Regression;
            seed.Instability = Math.Clamp(seed.Instability, 0f, 100f);
            var inst = seed.Instability;

            // Носитель излучает, но не мутирует.
            if (seed.IsMutable != PlantMutation.NoMutation)
            {
                var severity = BaselineSeverity;
                    if (inst >= StableBelow)
                    {
                        severity = Math.Max(severity, (inst - StableBelow) * SeverityScale);
                    if (inst >= SoftStrongAt) severity *= 2f;
                    if (seed.IsMutable == PlantMutation.HighlyMutable) severity *= 2f;
                    }
                    if (severity > 0f)
                        DriftSoft(comp, Math.Min(severity, MaxSeverity));

                    if (inst >= HardSpeciesAt && _species.Count > 0 && _random.Prob(inst / 200f))
                        ApplyMutation(uid, comp, _random.Pick(_species));
                    if (inst >= HardTraitAt && _hard.Count > 0)
                    {
                        var chance = 0.05f + 0.20f * ((inst - HardTraitAt) / 20f);
                        if (_random.Prob(chance))
                            ApplyMutation(uid, comp, _random.Pick(_hard));
                    }
            }
            comp.UpdateSpriteAfterUpdate = true;
        }
    }

    // Симметричный (50/50) относительный шаг; широкий коридор сохраняет характер сорта.
    private void DriftSoft(PlantHolderComponent comp, float severity)
    {
        var seed = comp.Seed!;
        foreach (var m in _soft)
        {
            if (m.Effect is not PlantChangeStat pcs)
                continue;
            if (!_random.Prob(Math.Min(m.BaseOdds * severity, 1f)))
                continue;

            var field = seed.GetType().GetField(pcs.TargetValue);
            if (field == null)
                continue;

            var dir = _random.Prob(0.5f) ? 1f : -1f;
            if (field.FieldType == typeof(float))
            {
                var cur = (float)field.GetValue(seed)!;
                var step = MathF.Max(0.1f, cur * DriftStepFraction);
                var next = MathF.Round(cur + dir * step, 1, MidpointRounding.AwayFromZero);
                field.SetValue(seed, Math.Clamp(next, pcs.MinValue * 0.25f, pcs.MaxValue * 2f));
            }
            else if (field.FieldType == typeof(int))
            {
                var cur = (int)field.GetValue(seed)!;
                var step = Math.Max(1, (int)MathF.Round(cur * DriftStepFraction));
                field.SetValue(seed, Math.Clamp(cur + (int)dir * step, (int)(pcs.MinValue * 0.25f), (int)(pcs.MaxValue * 2f)));
            }
        }
    }

    private void ApplyMutation(EntityUid uid, PlantHolderComponent comp, RandomPlantMutation m)
    {
        if (m.AppliesToPlant)
            m.Effect.Effect(new EntityEffectBaseArgs(uid, EntityManager));

        var seed = comp.Seed;
        if (seed != null && m.Persists && !seed.Mutations.Any(x => x.Name == m.Name))
            seed.Mutations.Add(m);
    }
}
