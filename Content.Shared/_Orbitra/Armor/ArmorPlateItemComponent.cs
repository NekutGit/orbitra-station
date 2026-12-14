using Content.Shared.Damage.Prototypes;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Orbitra.Armor;

/// <summary>
/// Компонент бронепластины, которая обеспечивает защиту и модификацию скорости при размещении внутри надетой одежды.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ArmorPlateItemComponent : Component
{
    /// <summary>
    /// Максимальная прочность бронепластины (порог урона до разрушения).
    /// </summary>
    [DataField, AutoNetworkedField]
    public FixedPoint2 MaxDurability = 150;

    /// <summary>
    /// Множитель скорости ходьбы носителя, пока пластина находится внутри надетой одежды.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float WalkSpeedModifier = 1f;

    /// <summary>
    /// Множитель скорости бега носителя, пока пластина находится внутри надетой одежды.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float SprintSpeedModifier = 1f;

    /// <summary>
    /// Коэффициенты урона по типам урона, как в ванильной броне (например, 0.7 снижает урон на 30% после плоского вычета).
    /// </summary>
    [DataField, AutoNetworkedField]
    public Dictionary<ProtoId<DamageTypePrototype>, float> AbsorptionRatios = new();

    /// <summary>
    /// Плоское количество поглощаемого урона по типам урона.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Dictionary<ProtoId<DamageTypePrototype>, float> AbsorptionAmount = new();

    /// <summary>
    /// Слоты экипировки, в которых одежда с этой пластиной внутри даёт защиту и модификаторы скорости.
    /// </summary>
    [DataField, AutoNetworkedField]
    public SlotFlags AllowedSlots = SlotFlags.OUTERCLOTHING | SlotFlags.INNERCLOTHING;

    /// <summary>
    /// Показывать ли характеристики защиты пластины при осмотре.
    /// </summary>
    [DataField]
    public bool ShowArmorOnExamine = true;

    /// <summary>
    /// Разрешена ли быстрая экипировка пластины в надетую одежду по клавише использования в руке.
    /// </summary>
    [DataField]
    public bool QuickEquip = true;
}
