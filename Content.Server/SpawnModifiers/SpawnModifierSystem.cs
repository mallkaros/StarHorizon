using Content.Server.Botany.Components;
using Content.Server.SpawnModifiers.Components;

namespace Content.Server.SpawnModifiers;

public sealed class SpawnModifierSystem : EntitySystem
{

    /// <summary>
    /// Applies all configured spawn modifiers to the newly spawned entity.
    /// </summary>
    public void ApplyModifiers(EntityUid source, EntityUid spawned)
    {
        if (source == spawned || !EntityManager.EntityExists(spawned))
            return;

        if (!TryComp<SpawnModifierComponent>(source, out var component))
            return;

        foreach (var modifier in component.Modifiers)
        {
            // Stop processing if the entity was deleted by a previous modifier.
            if (!EntityManager.EntityExists(spawned))
                return;

            modifier.Apply(source, spawned, this);
        }
    }

    /// <summary>
    /// Marks produce as unsuitable for seed extraction.
    /// Entities without ProduceComponent are ignored.
    /// </summary>
    public void MakeProduceSeedless(EntityUid uid)
    {
        if (!HasComp<ProduceComponent>(uid))
            return;

        EnsureComp<SeedlessProduceComponent>(uid);
    }
}
