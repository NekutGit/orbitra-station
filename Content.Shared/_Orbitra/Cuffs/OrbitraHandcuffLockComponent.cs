using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._Orbitra.Cuffs;

/// <summary>
/// Настраивает длительность снятия наручников с ключом и без ключа, а также урон при снятии без ключа.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class OrbitraHandcuffLockComponent : Component
{
    /// <summary>
    /// Включена ли механика замка для данных наручников.
    /// </summary>
    [DataField]
    public bool Enabled = true;

    /// <summary>
    /// Время самостоятельного снятия наручников без ключа (в секундах).
    /// </summary>
    [DataField]
    public float SelfUncuffTime = 90f;

    /// <summary>
    /// Время снятия наручников с посторонней помощью без ключа (в секундах).
    /// </summary>
    [DataField]
    public float OtherUncuffTime = 60f;

    /// <summary>
    /// Урон, наносимый цели при успешном снятии наручников без ключа и без импланта свободы.
    /// </summary>
    [DataField]
    public DamageSpecifier NoKeyDamage = new()
    {
        DamageDict =
        {
            ["Blunt"] = 5,
        },
    };
}
