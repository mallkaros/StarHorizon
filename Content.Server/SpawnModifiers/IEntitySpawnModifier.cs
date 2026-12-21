namespace Content.Server.SpawnModifiers;

/// <summary>
/// Defines a modifier applied to an entity spawned by another entity.
/// </summary>
public interface IEntitySpawnModifier
{
    /// <param name="source">Entity that spawned the new entity.</param>
    /// <param name="spawned">Newly spawned entity.</param>
    /// <param name="system">Spawn modifier system.</param>
    void Apply(EntityUid source, EntityUid spawned, SpawnModifierSystem system);
}
