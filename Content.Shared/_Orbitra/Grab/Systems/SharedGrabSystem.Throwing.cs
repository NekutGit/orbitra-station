using Content.Shared.Damage;
using Content.Shared._Orbitra.Grab.Components;
using Content.Shared.Throwing;
using Robust.Shared.Player;

namespace Content.Shared._Orbitra.Grab.Systems;

public sealed partial class SharedGrabSystem
{
    private void OnBeforeThrow(Entity<GrabberComponent> ent, ref BeforeThrowEvent args)
    {
        if (args.Cancelled ||
            ent.Comp.Grabbed is not { } grabbed ||
            ent.Comp.Stage < GrabStage.Hard)
        {
            return;
        }

        if (!_virtualQuery.TryComp(args.ItemUid, out var virtualItem) || virtualItem.BlockingEntity != grabbed)
            return;

        if (!_pullableQuery.TryComp(grabbed, out var pullable))
        {
            args.Cancelled = true;
            return;
        }

        if (!_pulling.TryStopPull(grabbed, pullable))
        {
            args.Cancelled = true;
            return;
        }

        var thrown = EnsureComp<GrabThrownComponent>(grabbed);
        var damage = ent.Comp.ThrowDamage * ent.Comp.ThrowDamageModifier;
        thrown.DamageOnCollide = new DamageSpecifier(damage);
        thrown.WallDamageOnCollide = new DamageSpecifier(damage);
        thrown.StaminaDamageOnCollide = ent.Comp.ThrowStaminaDamage;
        thrown.ThrowKnockdownTime = ent.Comp.ThrowKnockdownTime;
        thrown.CollideKnockdownTime = ent.Comp.ThrowCollideKnockdownTime;
        thrown.HasCollided = false;
        thrown.KnockedDownEntities.Clear();
        Dirty(grabbed, thrown);

        args.ItemUid = grabbed;
        args.ThrowSpeed = ent.Comp.ThrowSpeed;
    }

    private void OnGrabThrown(Entity<GrabThrownComponent> ent, ref ThrownEvent args)
    {
        if (ent.Comp.ThrowKnockdownTime > TimeSpan.Zero)
            _stun.TryKnockdown(ent.Owner, ent.Comp.ThrowKnockdownTime, force: true);
    }

    private void OnGrabThrowHit(Entity<GrabThrownComponent> ent, ref ThrowDoHitEvent args)
    {
        if (!_physicsQuery.HasComp(ent.Owner))
        {
            RemCompDeferred<GrabThrownComponent>(ent.Owner);
            return;
        }

        // Опрокидываем встречные сущности по пути падения (не более одного раза на цель за бросок).
        var knockedTarget = false;
        if (args.Target != ent.Owner &&
            _standingQuery.HasComp(args.Target) &&
            ent.Comp.KnockedDownEntities.Add(args.Target))
        {
            knockedTarget = true;

            if (ent.Comp.CollideKnockdownTime > TimeSpan.Zero)
                _stun.TryKnockdown(args.Target, ent.Comp.CollideKnockdownTime, force: true);

            if (ent.Comp.WallDamageOnCollide != null)
                _damageable.TryChangeDamage(args.Target, ent.Comp.WallDamageOnCollide, origin: ent.Owner);

            _color.RaiseEffect(Color.Red, new List<EntityUid> { args.Target }, Filter.Pvs(args.Target, entityManager: EntityManager));
        }

        if (ent.Comp.HasCollided)
            return;

        ent.Comp.HasCollided = true;
        Dirty(ent);

        if (ent.Comp.StaminaDamageOnCollide > 0f)
            _stamina.TakeStaminaDamage(ent.Owner, ent.Comp.StaminaDamageOnCollide);

        if (ent.Comp.DamageOnCollide != null)
            _damageable.TryChangeDamage(ent.Owner, ent.Comp.DamageOnCollide);

        if (!knockedTarget && ent.Comp.WallDamageOnCollide != null)
            _damageable.TryChangeDamage(args.Target, ent.Comp.WallDamageOnCollide, origin: ent.Owner);

        _color.RaiseEffect(Color.Red, new List<EntityUid> { ent.Owner }, Filter.Pvs(ent.Owner, entityManager: EntityManager));
    }

    private void OnGrabStopThrow(Entity<GrabThrownComponent> ent, ref StopThrowEvent args)
    {
        RemCompDeferred<GrabThrownComponent>(ent.Owner);
    }
}
