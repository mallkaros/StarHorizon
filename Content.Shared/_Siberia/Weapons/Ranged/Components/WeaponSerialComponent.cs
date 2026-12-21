using Robust.Shared.GameStates;

namespace Content.Shared._Siberia.Weapons.Ranged.Components;

public enum WeaponSerialType : byte
{
    //ОгнестрельноеЦ: AAAA-AAAA-AAAA
    Firearm,

    //Энергетическое(станнеры, плазменное, рентегновское и вся остальная шняга): ENR-AAA-AAA-AAA-AAA
    Energy,
}

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class WeaponSerialComponent : Component
{
    // Серийный номер. Генерируется один раз при появлении на карте.
    [DataField, AutoNetworkedField, ViewVariables(VVAccess.ReadWrite)]
    public string? SerialNumber;

    // Тип оружия определяет какой вид серийника будет.
    [DataField, AutoNetworkedField]
    public WeaponSerialType SerialType = WeaponSerialType.Firearm;

    // Есть ли у оружия серийный номер (для синдикатовского, вряд-ли они делают серийные номера). Если false — номер не генерируется,
    // при осмотре пишет что «отсутствует».
    [DataField, AutoNetworkedField]
    public bool HasSerial = true;
}
