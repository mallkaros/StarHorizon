using Content.Server.SpawnModifiers;

namespace Content.Server.SpawnModifiers.Components;

/// <summary>
/// Contains modifiers that are applied to entities spawned by this entity.
///
/// PROTOTYPE EXAMPLE:
///
/// - type: SpawnModifier
///   modifiers:
///   - !type:SeedlessProduceModifier {}
///
/// Multiple modifiers can be defined:
///
/// - type: SpawnModifier
///   modifiers:
///   - !type:SeedlessProduceModifier {}
///   - !type:AnotherSpawnModifier {}
/// </summary>
[RegisterComponent]
[Access(typeof(SpawnModifierSystem))]
public sealed partial class SpawnModifierComponent : Component
{
    /// <summary>
    /// Modifiers applied to every entity spawned by this source.
    /// </summary>
    [DataField("modifiers")]
    public List<IEntitySpawnModifier> Modifiers = new();
}
