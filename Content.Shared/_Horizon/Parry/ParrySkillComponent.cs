using Robust.Shared.GameStates;

namespace Content.Shared._Horizon.Parry;

[RegisterComponent, NetworkedComponent]
public sealed partial class ParrySkillComponent : Component
{
    [DataField] public float Window = 0.35f;
    [DataField] public float Range = 2.2f;
    [DataField] public float Arc = 180f;
    [DataField] public bool HeavyOnly = false;
    [DataField] public float PassiveChance = 0.25f;
}
