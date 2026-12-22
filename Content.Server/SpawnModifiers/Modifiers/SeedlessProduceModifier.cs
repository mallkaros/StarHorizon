using Content.Server.SpawnModifiers;

namespace Content.Server.SpawnModifiers.Modifiers;

/// <summary>
/// Makes spawned produce seedless.
/// Entities without ProduceComponent are ignored.
/// </summary>
[Serializable, DataDefinition]
public sealed partial class SeedlessProduceModifier : IEntitySpawnModifier
{
    public void Apply(EntityUid source, EntityUid spawned, SpawnModifierSystem system)
    {
        system.MakeProduceSeedless(spawned);
    }
}
