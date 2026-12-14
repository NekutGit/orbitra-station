using Content.Shared.Damage;
using Content.Shared._Orbitra.Grab.Systems;
using Robust.Shared.GameStates;

namespace Content.Shared._Orbitra.Grab.Components;

/// <summary>
/// Временный маркер сущности, брошенной из захвата, чтобы нанести урон ей и цели при столкновении.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(SharedGrabSystem))]
public sealed partial class GrabThrownComponent : Component
{
    /// <summary>
    /// Урон, наносимый брошенной сущности при столкновении с твёрдым препятствием.
    /// </summary>
    [DataField, AutoNetworkedField]
    public DamageSpecifier? DamageOnCollide;

    /// <summary>
    /// Урон, наносимый объекту, в который врезалась брошенная из захвата сущность.
    /// </summary>
    [DataField, AutoNetworkedField]
    public DamageSpecifier? WallDamageOnCollide;

    /// <summary>
    /// Урон выносливости, наносимый брошенной сущности при столкновении.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float StaminaDamageOnCollide;

    /// <summary>
    /// Длительность опрокидывания самой брошенной сущности.
    /// </summary>
    [DataField, AutoNetworkedField]
    public TimeSpan ThrowKnockdownTime = TimeSpan.FromSeconds(2.5);

    /// <summary>
    /// Длительность опрокидывания встречных сущностей при столкновении в полёте.
    /// </summary>
    [DataField, AutoNetworkedField]
    public TimeSpan CollideKnockdownTime = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Предотвращает повторное применение урона брошенной сущности за один бросок.
    /// </summary>
    [AutoNetworkedField]
    public bool HasCollided;

    /// <summary>
    /// Сущности, уже сбитые с ног в ходе текущего броска.
    /// </summary>
    [ViewVariables]
    public HashSet<EntityUid> KnockedDownEntities = new();
}
