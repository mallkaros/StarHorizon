using Content.Server.Chat.Systems;
using Content.Server.NPC.Components;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server.NPC.Systems;

public sealed class RandomBarkSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RandomBarkComponent, ComponentStartup>(OnStartup);
    }

    private void OnStartup(EntityUid uid, RandomBarkComponent component, ComponentStartup args)
    {
        ScheduleNext(component);
    }

    private void ScheduleNext(RandomBarkComponent component)
    {
        var mult = Math.Max(0.1f, component.BarkMultiplier);
        var delay = _random.NextFloat(component.MinTime, component.MaxTime) / mult;
        component.NextBark = _timing.CurTime + TimeSpan.FromSeconds(delay);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var curTime = _timing.CurTime;

        var query = EntityQueryEnumerator<RandomBarkComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (curTime < comp.NextBark)
                continue;

            ScheduleNext(comp);

            if (comp.Barks.Count == 0 || !_mobState.IsAlive(uid))
                continue;

            var bark = _random.Pick(comp.Barks);
            _chat.TrySendInGameICMessage(uid, bark, InGameICChatType.Speak, false);
        }
    }
}
