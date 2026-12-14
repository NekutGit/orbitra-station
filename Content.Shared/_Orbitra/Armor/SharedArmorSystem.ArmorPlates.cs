using Content.Shared._Orbitra.Armor;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;

#pragma warning disable IDE0130 // Пространство имён не совпадает со структурой папок ради расширения ванильного partial-класса.
namespace Content.Shared.Armor;

public abstract partial class SharedArmorSystem
{
    [Dependency] private ArmorPlateItemSystem _armorPlates = default!;

    /// <summary>
    /// Возвращает объединённый набор модификаторов брони для отображения при осмотре.
    /// </summary>
    private DamageModifierSet GetArmorExamineModifiers(EntityUid uid, DamageModifierSet baseModifiers)
    {
        var modifiers = new DamageModifierSet
        {
            Coefficients = new(baseModifiers.Coefficients),
            FlatReductions = new(baseModifiers.FlatReductions),
        };

        var ev = new ModifyArmorExamineEvent(modifiers);
        RaiseLocalEvent(uid, ref ev);

        return ev.Modifiers;
    }

    /// <summary>
    /// Применяет максимальную защиту между бронёй одежды и вложенными бронепластинами без суммирования.
    /// </summary>
    private bool TryApplyOrbitraArmorWithPlates(EntityUid uid, DamageModifierSet baseModifiers, DamageModifyEvent args)
    {
        return _armorPlates.TryApplyCombinedArmorDamage(uid, baseModifiers, args);
    }
}

/// <summary>
/// Событие на сущности с бронёй, позволяющее объединить дополнительные модификаторы защиты при осмотре.
/// </summary>
[ByRefEvent]
public record struct ModifyArmorExamineEvent(DamageModifierSet Modifiers);
