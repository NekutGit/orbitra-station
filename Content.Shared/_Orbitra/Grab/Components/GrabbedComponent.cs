using Content.Shared.Alert;
using Content.Shared._Orbitra.Grab.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Orbitra.Grab.Components;

/// <summary>
/// Хранит активное состояние захвата для сущности, которую удерживает другая сущность.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
[Access(typeof(SharedGrabSystem))]
public sealed partial class GrabbedComponent : Component
{
    /// <summary>
    /// Сущность, которая в данный момент удерживает эту сущность.
    /// </summary>
    [AutoNetworkedField]
    public EntityUid Grabber = EntityUid.Invalid;

    /// <summary>
    /// Текущая стадия силы захвата.
    /// </summary>
    [AutoNetworkedField]
    public GrabStage Stage = GrabStage.No;

    /// <summary>
    /// Базовый шанс вырваться из захвата при попытке движения.
    /// </summary>
    [AutoNetworkedField]
    public float EscapeChance = 1f;

    /// <summary>
    /// Накопленный бонус к шансу освободиться после неудачных попыток на текущей стадии захвата.
    /// </summary>
    [AutoNetworkedField]
    public float EscapeChanceBonus;

    /// <summary>
    /// Время следующей доступной попытки вырваться движением.
    /// </summary>
    [AutoNetworkedField, AutoPausedField]
    public TimeSpan NextEscapeAttempt;

    /// <summary>
    /// Перезарядка между попытками вырваться движением.
    /// </summary>
    [DataField]
    public TimeSpan EscapeAttemptCooldown = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Дополнительный шанс освободиться, добавляемый после каждой неудачной попытки.
    /// </summary>
    [DataField]
    public float EscapeChanceBonusPerFail = 0.15f;

    /// <summary>
    /// Идентификатор алерта, отображаемого удерживаемой сущности.
    /// </summary>
    [DataField]
    public ProtoId<AlertPrototype> GrabbedAlert = "OrbitraGrabbed";
}
