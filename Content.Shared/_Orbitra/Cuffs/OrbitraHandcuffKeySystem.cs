using Content.Shared.Cuffs;
using Content.Shared.Cuffs.Components;
using Content.Shared.Interaction;

namespace Content.Shared._Orbitra.Cuffs;

/// <summary>
/// Позволяет снимать наручники при прямом применении ключа службы безопасности на закованную цель.
/// </summary>
public sealed partial class OrbitraHandcuffKeySystem : EntitySystem
{
    [Dependency] private SharedCuffableSystem _cuffable = default!;

    private EntityQuery<CuffableComponent> _cuffableQuery;

    public override void Initialize()
    {
        base.Initialize();

        _cuffableQuery = GetEntityQuery<CuffableComponent>();

        SubscribeLocalEvent<OrbitraHandcuffKeyComponent, AfterInteractEvent>(OnAfterInteract);
    }

    private void OnAfterInteract(Entity<OrbitraHandcuffKeyComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { Valid: true } target)
            return;

        if (!_cuffableQuery.TryComp(target, out var cuffable) || cuffable.CuffedHandCount <= 0)
            return;

        _cuffable.TryUncuff((target, cuffable), args.User);
        args.Handled = true;
    }
}
