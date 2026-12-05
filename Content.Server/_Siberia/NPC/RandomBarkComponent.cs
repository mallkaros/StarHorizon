using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server.NPC.Components;

[RegisterComponent]
public sealed partial class RandomBarkComponent : Component
{
    [DataField("barks", required: true)]
    public List<string> Barks = new();

    [DataField("barkMultiplier")]
    public float BarkMultiplier = 1f;

    [DataField("minTime")]
    public float MinTime = 45f;

    [DataField("maxTime")]
    public float MaxTime = 120f;

    [DataField("nextBark", customTypeSerializer: typeof(TimeOffsetSerializer))]
    public TimeSpan NextBark = TimeSpan.Zero;
}
