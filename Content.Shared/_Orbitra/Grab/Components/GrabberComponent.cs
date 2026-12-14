using Content.Shared.Alert;
using Content.Shared.Damage;
using Content.Shared._Orbitra.Grab.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Orbitra.Grab.Components;

/// <summary>
/// Хранит активное состояние захвата для сущности, удерживающей другую сущность.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
[Access(typeof(SharedGrabSystem))]
public sealed partial class GrabberComponent : Component
{
    /// <summary>
    /// Сущность, которая сейчас находится в захвате.
    /// </summary>
    [AutoNetworkedField]
    public EntityUid? Grabbed;

    /// <summary>
    /// Текущая стадия силы захвата.
    /// </summary>
    [AutoNetworkedField]
    public GrabStage Stage = GrabStage.No;

    /// <summary>
    /// Время, когда захват можно снова усилить или нанести урон выносливости при удушении.
    /// </summary>
    [AutoNetworkedField, AutoPausedField]
    public TimeSpan NextStageChange;

    /// <summary>
    /// Перезарядка между сменами стадии захвата.
    /// </summary>
    [DataField]
    public TimeSpan StageChangeCooldown = TimeSpan.FromSeconds(1.5);

    /// <summary>
    /// Идентификатор алерта, отображаемого удерживающей сущности.
    /// </summary>
    [DataField]
    public ProtoId<AlertPrototype> GrabbingAlert = "OrbitraGrabbing";

    /// <summary>
    /// Шансы освободиться по стадиям захвата, когда цель пытается вырваться движением.
    /// </summary>
    [DataField]
    public Dictionary<GrabStage, float> EscapeChances = new()
    {
        { GrabStage.No, 1f },
        { GrabStage.Soft, 0.7f },
        { GrabStage.Hard, 0.4f },
        { GrabStage.Suffocate, 0.1f },
    };

    /// <summary>
    /// Урон выносливости при повторном усилении уже удушающего захвата.
    /// </summary>
    [DataField]
    public float SuffocateStaminaDamage = 10f;

    /// <summary>
    /// Множитель урона для сущностей, брошенных из крепкого или удушающего захвата.
    /// </summary>
    [DataField]
    public float ThrowDamageModifier = 1f;

    /// <summary>
    /// Базовый урон, наносимый брошенной сущности и поражённой цели после броска из захвата.
    /// </summary>
    [DataField]
    public DamageSpecifier ThrowDamage = new()
    {
        DamageDict = new()
        {
            { "Blunt", 5 },
        },
    };

    /// <summary>
    /// Базовая скорость броска удерживаемой сущности из крепкого захвата.
    /// </summary>
    [DataField]
    public float ThrowSpeed = 10f;

    /// <summary>
    /// Длительность опрокидывания сущности после броска из захвата.
    /// </summary>
    [DataField]
    public TimeSpan ThrowKnockdownTime = TimeSpan.FromSeconds(2.5);

    /// <summary>
    /// Длительность опрокидывания встречных сущностей, сбитых по пути броска.
    /// </summary>
    [DataField]
    public TimeSpan ThrowCollideKnockdownTime = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Урон выносливости, наносимый брошенной из захвата сущности при столкновении.
    /// </summary>
    [DataField]
    public float ThrowStaminaDamage = 65f;

    /// <summary>
    /// Количество дополнительных виртуальных предметов в руках, требуемое для каждой стадии захвата.
    /// </summary>
    [DataField]
    public Dictionary<GrabStage, int> VirtualItemStageCount = new()
    {
        { GrabStage.Suffocate, 1 },
    };

    /// <summary>
    /// Дополнительные виртуальные предметы, созданные стадиями захвата. Базовый виртуальный предмет принадлежит тяге.
    /// </summary>
    [ViewVariables]
    public List<EntityUid> VirtualItems = new();

    /// <summary>
    /// Виртуальные предметы, которые в данный момент удаляются самой системой захвата.
    /// </summary>
    [ViewVariables]
    public HashSet<EntityUid> DeletingVirtualItems = new();
}
