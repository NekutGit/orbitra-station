using Content.Shared.Foldable;
using Robust.Shared.Network;

namespace Content.Shared._Orbitra.Clothing;

/// <summary>
/// Управляет добавлением и удалением компонентов из <see cref="OrbitraFoldedComponentsComponent"/> при изменении состояния <see cref="FoldableComponent"/>.
/// </summary>
public sealed partial class OrbitraFoldedComponentsSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;

    private EntityQuery<FoldableComponent> _foldableQuery;

    public override void Initialize()
    {
        base.Initialize();

        _foldableQuery = GetEntityQuery<FoldableComponent>();

        SubscribeLocalEvent<OrbitraFoldedComponentsComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<OrbitraFoldedComponentsComponent, FoldedEvent>(OnFolded);
    }

    private void OnStartup(Entity<OrbitraFoldedComponentsComponent> ent, ref ComponentStartup args)
    {
        if (_foldableQuery.TryComp(ent.Owner, out var foldable) && foldable.IsFolded)
            ApplyFoldedState(ent, true);
    }

    private void OnFolded(Entity<OrbitraFoldedComponentsComponent> ent, ref FoldedEvent args)
    {
        ApplyFoldedState(ent, args.IsFolded);
    }

    private void ApplyFoldedState(Entity<OrbitraFoldedComponentsComponent> ent, bool isFolded)
    {
        // Сетевые компоненты (FlashImmunity, SecHUD) добавляются и удаляются только на сервере,
        // чтобы не вызывать рассинхрон и исключения при клиентском предсказании.
        if (_net.IsClient || TerminatingOrDeleted(ent.Owner))
            return;

        if (isFolded)
            EntityManager.AddComponents(ent.Owner, ent.Comp.Components, removeExisting: true);
        else
            EntityManager.RemoveComponents(ent.Owner, ent.Comp.Components);
    }
}
