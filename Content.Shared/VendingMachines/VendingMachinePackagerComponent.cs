using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype;

namespace Content.Shared.VendingMachines;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class VendingMachinePackagerComponent : Component
{
    /// <summary>
    /// Prototype of the package dispensed by this vending machine.
    /// </summary>
    [DataField("packagePrototype",
        customTypeSerializer: typeof(PrototypeIdSerializer<EntityPrototype>),
        required: true)]
    public string PackagePrototype = string.Empty;

    /// <summary>
    /// Number of items placed inside each package.
    /// Items not listed here have an amount of 1.
    /// </summary>
    [DataField("itemAmounts"), AutoNetworkedField]
    public Dictionary<string, int> ItemAmounts = new();
    /// <summary>
    /// Custom vending price per individual item.
    /// Overrides the prototype's vending price.
    /// </summary>
    [DataField("itemPrices"), AutoNetworkedField]
public Dictionary<string, int> ItemPrices = new();

    public int GetAmount(string itemId)
    {
        if (!ItemAmounts.TryGetValue(itemId, out var amount))
            return 1;

        return Math.Max(1, amount);
    }
}
