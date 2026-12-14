using Content.Shared._Orbitra.Cuffs;
using Content.Shared.Cuffs.Components;
using Content.Shared.Damage.Systems;

#pragma warning disable IDE0130 // Пространство имён не совпадает со структурой папок ради расширения ванильного partial-класса.
namespace Content.Shared.Cuffs;

public abstract partial class SharedCuffableSystem
{
    [Dependency] private DamageableSystem _orbitraDamageable = default!;

    /// <summary>
    /// Возвращает базовую длительность снятия наручников с учётом наличия ключа службы безопасности в руках.
    /// </summary>
    public float GetOrbitraUncuffDuration(EntityUid user, Entity<HandcuffComponent> cuff, bool isOwner)
    {
        if (!TryComp<OrbitraHandcuffLockComponent>(cuff.Owner, out var lockComp) ||
            !lockComp.Enabled ||
            cuff.Comp.BreakOnRemove)
        {
            return isOwner ? cuff.Comp.BreakoutTime : cuff.Comp.UncuffTime;
        }

        if (IsHoldingHandcuffKey(user))
            return cuff.Comp.UncuffTime;

        return isOwner ? lockComp.SelfUncuffTime : lockComp.OtherUncuffTime;
    }

    /// <summary>
    /// Проверяет, держит ли пользователь ключ от наручников в одной из рук.
    /// </summary>
    public bool IsHoldingHandcuffKey(EntityUid user)
    {
        foreach (var item in _hands.EnumerateHeld(user))
        {
            if (HasComp<OrbitraHandcuffKeyComponent>(item))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Наносит урон цели при успешном ручном снятии наручников без ключа (имплант свободы не проходит через DoAfter).
    /// </summary>
    private void OnOrbitraManualUncuffCompleted(EntityUid target, EntityUid user, EntityUid cuffUid, bool usedKey)
    {
        if (usedKey)
            return;

        if (!TryComp<OrbitraHandcuffLockComponent>(cuffUid, out var lockComp) || !lockComp.Enabled)
            return;

        if (TryComp<HandcuffComponent>(cuffUid, out var cuff) && cuff.BreakOnRemove)
            return;

        if (lockComp.NoKeyDamage.Empty)
            return;

        _orbitraDamageable.TryChangeDamage(
            target,
            lockComp.NoKeyDamage,
            ignoreResistances: true,
            interruptsDoAfters: false,
            origin: user);
    }
}
