using Content.Server.Body.Systems;
using Content.Shared._Orbitra.Grab;
using Content.Shared._Orbitra.Grab.Components;

namespace Content.Server._Orbitra.Body;

/// <summary>
/// Связывает удушающий захват с событием проверки возможности дыхания респиратора.
/// </summary>
public sealed partial class GrabRespiratorSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GrabbedComponent, CanBreatheEvent>(OnCanBreathe);
    }

    private void OnCanBreathe(Entity<GrabbedComponent> ent, ref CanBreatheEvent args)
    {
        if (ent.Comp.Stage >= GrabStage.Suffocate)
            args.Cancelled = true;
    }
}
