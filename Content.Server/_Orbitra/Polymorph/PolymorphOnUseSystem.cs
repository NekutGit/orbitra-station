using Content.Shared.Interaction.Events;
using Content.Shared.Polymorph;

namespace Content.Server._Orbitra.Polymorph;

public sealed class PolymorphOnUseSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PolymorphOnUseComponent, UseInHandEvent>(OnUse);
    }

    private void OnUse(EntityUid uid, PolymorphOnUseComponent component, UseInHandEvent args)
    {
        if (args.Handled)
            return;

        var ev = new PolymorphActionEvent(component.ProtoId);
        RaiseLocalEvent(args.User, ev);

        args.Handled = true;
    }
}
