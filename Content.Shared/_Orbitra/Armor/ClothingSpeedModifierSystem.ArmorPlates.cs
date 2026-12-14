using Robust.Shared.Utility;

#pragma warning disable IDE0130 // Пространство имён не совпадает со структурой папок ради расширения ванильного partial-класса.
namespace Content.Shared.Clothing;

public sealed partial class ClothingSpeedModifierSystem
{
    /// <summary>
    /// Возвращает итоговые модификаторы скорости одежды для отображения при осмотре с учётом вложенных предметов (например, бронепластин).
    /// </summary>
    private (float WalkModifier, float SprintModifier) GetClothingSpeedExamineModifiers(
        EntityUid uid,
        float walkModifier,
        float sprintModifier)
    {
        var ev = new ModifyClothingSpeedExamineEvent(walkModifier, sprintModifier);
        RaiseLocalEvent(uid, ref ev);
        return (ev.WalkModifier, ev.SprintModifier);
    }

    /// <summary>
    /// Формирует разметку осмотра изменения скорости в формате ванильного <see cref="ClothingSpeedModifierSystem"/>.
    /// </summary>
    public FormattedMessage? BuildSpeedExamineMessage(float walkModifier, float sprintModifier)
    {
        var walkModifierPercentage = MathF.Round((1.0f - walkModifier) * 100f, 1);
        var sprintModifierPercentage = MathF.Round((1.0f - sprintModifier) * 100f, 1);

        if (walkModifierPercentage == 0.0f && sprintModifierPercentage == 0.0f)
            return null;

        var msg = new FormattedMessage();

        if (MathHelper.CloseTo(walkModifierPercentage, sprintModifierPercentage, 0.5f))
        {
            if (walkModifierPercentage < 0.0f)
            {
                msg.AddMarkupOrThrow(Loc.GetString(
                    "clothing-speed-increase-equal-examine",
                    ("walkSpeed", (int) MathF.Abs(walkModifierPercentage)),
                    ("runSpeed", (int) MathF.Abs(sprintModifierPercentage))));
            }
            else
            {
                msg.AddMarkupOrThrow(Loc.GetString(
                    "clothing-speed-decrease-equal-examine",
                    ("walkSpeed", (int) walkModifierPercentage),
                    ("runSpeed", (int) sprintModifierPercentage)));
            }
        }
        else
        {
            if (sprintModifierPercentage < 0.0f)
                msg.AddMarkupOrThrow(Loc.GetString("clothing-speed-increase-run-examine", ("runSpeed", (int) MathF.Abs(sprintModifierPercentage))));
            else if (sprintModifierPercentage > 0.0f)
                msg.AddMarkupOrThrow(Loc.GetString("clothing-speed-decrease-run-examine", ("runSpeed", (int) sprintModifierPercentage)));

            if (walkModifierPercentage != 0.0f && sprintModifierPercentage != 0.0f)
                msg.PushNewline();

            if (walkModifierPercentage < 0.0f)
                msg.AddMarkupOrThrow(Loc.GetString("clothing-speed-increase-walk-examine", ("walkSpeed", (int) MathF.Abs(walkModifierPercentage))));
            else if (walkModifierPercentage > 0.0f)
                msg.AddMarkupOrThrow(Loc.GetString("clothing-speed-decrease-walk-examine", ("walkSpeed", (int) walkModifierPercentage)));
        }

        return msg;
    }
}

/// <summary>
/// Событие на одежде для объединения модификаторов скорости при осмотре.
/// </summary>
[ByRefEvent]
public record struct ModifyClothingSpeedExamineEvent(float WalkModifier, float SprintModifier);
