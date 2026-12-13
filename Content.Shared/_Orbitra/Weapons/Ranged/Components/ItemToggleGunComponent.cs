using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Maths;

namespace Content.Shared._Orbitra.Weapons.Ranged.Components;

/// <summary>
/// Handles the changes to the gun component when toggled.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ItemToggleGunComponent : Component
{
    /// <summary>
    ///     The noise this item makes when fired with it on.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public SoundSpecifier? ActivatedSoundFire;

    /// <summary>
    ///     The noise this item makes when fired with it off.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public SoundSpecifier? DeactivatedSoundFire;

    /// <summary>
    ///     Fire rate of this item when activated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public float? ActivatedFirerate;

    /// <summary>
    ///     Fire rate of this item when deactivated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public float? DeactivatedFirerate;

    /// <summary>
    ///     Max Angle Recoil of this item when activated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public Angle? ActivatedMaxAngle;

    /// <summary>
    ///     Max Angle Recoil of this item when deactivated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public Angle? DeactivatedMaxAngle;

    /// <summary>
    ///     Min Angle Recoil of this item when activated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public Angle? ActivatedMinAngle;

    /// <summary>
    ///     Min Angle Recoil of this item when deactivated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public Angle? DeactivatedMinAngle;

    /// <summary>
    ///     Angle increase of Recoil of this item when activated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public Angle? ActivatedAngleIncrease;

    /// <summary>
    ///     Angle increase of Recoil of this item when deactivated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public Angle? DeactivatedAngleIncrease;

    /// <summary>
    ///     Angle Decay of Recoil of this item when activated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public Angle? ActivatedAngleDecay;

    /// <summary>
    ///     Angle Decay of Recoil of this item when deactivated.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), DataField, AutoNetworkedField]
    public Angle? DeactivatedAngleDecay;
}
