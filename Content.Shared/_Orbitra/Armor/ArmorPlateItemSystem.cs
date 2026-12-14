using Content.Shared.Armor;
using Content.Shared.Clothing;
using Content.Shared.Clothing.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Movement.Systems;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Verbs;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Orbitra.Armor;

/// <summary>
/// Обрабатывает защиту, перенос избыточного урона, прочность, быструю экипировку и модификаторы скорости для бронепластин внутри одежды.
/// </summary>
public sealed partial class ArmorPlateItemSystem : EntitySystem
{
    [Dependency] private ClothingSpeedModifierSystem _clothingSpeed = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private ItemSlotsSystem _itemSlots = default!;
    [Dependency] private MovementSpeedModifierSystem _movementSpeed = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedStorageSystem _storage = default!;

    private EntityQuery<ArmorComponent> _armorQuery;
    private EntityQuery<ArmorPlateItemComponent> _plateQuery;
    private EntityQuery<ClothingComponent> _clothingQuery;
    private EntityQuery<ClothingSpeedModifierComponent> _clothingSpeedQuery;
    private EntityQuery<ContainerManagerComponent> _containerManagerQuery;
    private EntityQuery<DamageableComponent> _damageableQuery;
    private EntityQuery<InventoryComponent> _inventoryQuery;
    private EntityQuery<ItemSlotsComponent> _itemSlotsQuery;
    private EntityQuery<MaskComponent> _maskQuery;
    private EntityQuery<StorageComponent> _storageQuery;

    public override void Initialize()
    {
        base.Initialize();

        _armorQuery = GetEntityQuery<ArmorComponent>();
        _plateQuery = GetEntityQuery<ArmorPlateItemComponent>();
        _clothingQuery = GetEntityQuery<ClothingComponent>();
        _clothingSpeedQuery = GetEntityQuery<ClothingSpeedModifierComponent>();
        _containerManagerQuery = GetEntityQuery<ContainerManagerComponent>();
        _damageableQuery = GetEntityQuery<DamageableComponent>();
        _inventoryQuery = GetEntityQuery<InventoryComponent>();
        _itemSlotsQuery = GetEntityQuery<ItemSlotsComponent>();
        _maskQuery = GetEntityQuery<MaskComponent>();
        _storageQuery = GetEntityQuery<StorageComponent>();

        SubscribeLocalEvent<ClothingComponent, InventoryRelayedEvent<DamageModifyEvent>>(
            OnClothingDamageModify,
            before: [typeof(SharedArmorSystem)]);
        SubscribeLocalEvent<ClothingComponent, InventoryRelayedEvent<CoefficientQueryEvent>>(OnClothingCoefficientQuery);
        SubscribeLocalEvent<ClothingComponent, InventoryRelayedEvent<RefreshMovementSpeedModifiersEvent>>(OnClothingRefreshMoveSpeed);
        SubscribeLocalEvent<ClothingComponent, EntInsertedIntoContainerMessage>(OnClothingContainerChanged);
        SubscribeLocalEvent<ClothingComponent, EntRemovedFromContainerMessage>(OnClothingContainerChanged);
        SubscribeLocalEvent<ClothingComponent, ModifyArmorExamineEvent>(OnClothingModifyArmorExamine);
        SubscribeLocalEvent<ClothingComponent, ModifyClothingSpeedExamineEvent>(OnClothingModifySpeedExamine);
        SubscribeLocalEvent<ClothingComponent, GetVerbsEvent<ExamineVerb>>(OnClothingVerbExamine);
        SubscribeLocalEvent<ArmorPlateItemComponent, GetVerbsEvent<ExamineVerb>>(OnPlateVerbExamine);
        SubscribeLocalEvent<ArmorPlateItemComponent, UseInHandEvent>(OnPlateUseInHand);
    }

    private void OnClothingDamageModify(Entity<ClothingComponent> ent, ref InventoryRelayedEvent<DamageModifyEvent> args)
    {
        // Для одежды с собственным ArmorComponent комбинированный расчёт выполняет SharedArmorSystem.
        if (_armorQuery.HasComp(ent.Owner) || IsMaskToggled(ent.Owner))
            return;

        if (ent.Comp.InSlotFlag is not { } inSlot)
            return;

        var plates = new List<Entity<ArmorPlateItemComponent>>();
        CollectActivePlates(ent.Owner, inSlot, plates);
        if (plates.Count == 0)
            return;

        var maxRatios = new Dictionary<ProtoId<DamageTypePrototype>, float>();
        var maxAmounts = new Dictionary<ProtoId<DamageTypePrototype>, float>();
        ComputeCombinedStats(plates, maxRatios, maxAmounts);

        var intendedAbsorbed = new DamageSpecifier();
        foreach (var (type, value) in args.Args.Damage.DamageDict)
        {
            if (value <= FixedPoint2.Zero)
                continue;

            var flat = maxAmounts.TryGetValue(type, out var rawFlat) ? MathF.Max(0f, rawFlat) : 0f;
            var coefficient = maxRatios.TryGetValue(type, out var rawCoeff) ? Math.Clamp(rawCoeff, 0f, 1f) : 1f;

            if (flat <= 0f && coefficient >= 1f)
                continue;

            var damageFloat = value.Float();
            var afterFlat = MathF.Max(0f, damageFloat - flat);
            var afterCoeff = afterFlat * coefficient;
            var absorbed = FixedPoint2.Clamp(FixedPoint2.New(damageFloat - afterCoeff), FixedPoint2.Zero, value);

            if (absorbed > FixedPoint2.Zero)
                intendedAbsorbed.DamageDict[type] = absorbed;
        }

        if (intendedAbsorbed.Empty)
            return;

        var actuallyAbsorbed = DistributeDamageToPlates(plates, intendedAbsorbed, args.Args.Origin);
        if (actuallyAbsorbed.Empty)
            return;

        var newDamage = new DamageSpecifier();
        newDamage.DamageDict.EnsureCapacity(args.Args.Damage.DamageDict.Count);

        foreach (var (type, value) in args.Args.Damage.DamageDict)
        {
            var adjusted = value;
            if (actuallyAbsorbed.DamageDict.TryGetValue(type, out var absorbed))
            {
                adjusted -= absorbed;
                if (adjusted <= FixedPoint2.Zero)
                    continue;
            }

            if (adjusted != FixedPoint2.Zero)
                newDamage.DamageDict[type] = adjusted;
        }

        args.Args.Damage = newDamage;
    }

    private void OnClothingCoefficientQuery(Entity<ClothingComponent> ent, ref InventoryRelayedEvent<CoefficientQueryEvent> args)
    {
        // Для одежды с ArmorComponent коэффициенты объединяются внутри SharedArmorSystem.
        if (_armorQuery.HasComp(ent.Owner) || IsMaskToggled(ent.Owner))
            return;

        if (ent.Comp.InSlotFlag is not { } inSlot)
            return;

        var plates = new List<Entity<ArmorPlateItemComponent>>();
        CollectActivePlates(ent.Owner, inSlot, plates);
        if (plates.Count == 0)
            return;

        var maxRatios = new Dictionary<ProtoId<DamageTypePrototype>, float>();
        var maxAmounts = new Dictionary<ProtoId<DamageTypePrototype>, float>();
        ComputeCombinedStats(plates, maxRatios, maxAmounts);

        foreach (var (type, rawCoeff) in maxRatios)
        {
            var coefficient = Math.Clamp(rawCoeff, 0f, 1f);
            if (coefficient >= 1f)
                continue;

            args.Args.DamageModifiers.Coefficients[type] =
                args.Args.DamageModifiers.Coefficients.TryGetValue(type, out var existing)
                    ? existing * coefficient
                    : coefficient;
        }
    }

    private void OnClothingRefreshMoveSpeed(Entity<ClothingComponent> ent, ref InventoryRelayedEvent<RefreshMovementSpeedModifiersEvent> args)
    {
        if (ent.Comp.InSlotFlag is not { } inSlot)
            return;

        var plates = new List<Entity<ArmorPlateItemComponent>>();
        CollectActivePlates(ent.Owner, inSlot, plates);
        if (plates.Count == 0)
            return;

        foreach (var plate in plates)
        {
            args.Args.ModifySpeed(plate.Comp.WalkSpeedModifier, plate.Comp.SprintSpeedModifier);
        }
    }

    private void OnClothingContainerChanged(Entity<ClothingComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (!_plateQuery.HasComp(args.Entity))
            return;

        RefreshWearerSpeed(ent.Owner);
    }

    private void OnClothingContainerChanged(Entity<ClothingComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (!_plateQuery.HasComp(args.Entity))
            return;

        RefreshWearerSpeed(ent.Owner);
    }

    private void OnClothingModifyArmorExamine(Entity<ClothingComponent> ent, ref ModifyArmorExamineEvent args)
    {
        var plates = new List<Entity<ArmorPlateItemComponent>>();
        CollectActivePlates(ent.Owner, ent.Comp.Slots, plates);
        if (plates.Count == 0)
            return;

        var maxRatios = new Dictionary<ProtoId<DamageTypePrototype>, float>();
        var maxAmounts = new Dictionary<ProtoId<DamageTypePrototype>, float>();
        ComputeCombinedStats(plates, maxRatios, maxAmounts);

        // Выбираем максимальную защиту между одеждой и пластинами без суммирования:
        // для коэффициентов меньшее значение означает более сильное снижение урона.
        foreach (var (type, rawCoeff) in maxRatios)
        {
            var coefficient = Math.Clamp(rawCoeff, 0f, 1f);
            if (coefficient >= 1f)
                continue;

            if (!args.Modifiers.Coefficients.TryGetValue(type, out var existing) || coefficient < existing)
                args.Modifiers.Coefficients[type] = coefficient;
        }

        foreach (var (type, amount) in maxAmounts)
        {
            if (amount <= 0f)
                continue;

            if (!args.Modifiers.FlatReductions.TryGetValue(type, out var existing) || amount > existing)
                args.Modifiers.FlatReductions[type] = amount;
        }
    }

    private void OnClothingModifySpeedExamine(Entity<ClothingComponent> ent, ref ModifyClothingSpeedExamineEvent args)
    {
        var plates = new List<Entity<ArmorPlateItemComponent>>();
        CollectActivePlates(ent.Owner, ent.Comp.Slots, plates);
        if (plates.Count == 0)
            return;

        for (var i = 0; i < plates.Count; i++)
        {
            args.WalkModifier *= plates[i].Comp.WalkSpeedModifier;
            args.SprintModifier *= plates[i].Comp.SprintSpeedModifier;
        }
    }

    private void OnPlateUseInHand(Entity<ArmorPlateItemComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        if (!TryQuickEquipPlate(ent, args.User))
            return;

        args.Handled = true;
        args.ApplyDelay = false;
    }

    private void OnClothingVerbExamine(Entity<ClothingComponent> ent, ref GetVerbsEvent<ExamineVerb> args)
    {
        if (!args.CanInteract || !args.CanAccess)
            return;

        var plates = new List<Entity<ArmorPlateItemComponent>>();
        CollectActivePlates(ent.Owner, ent.Comp.Slots, plates);
        if (plates.Count == 0)
            return;

        if (!_armorQuery.HasComp(ent.Owner))
        {
            var maxRatios = new Dictionary<ProtoId<DamageTypePrototype>, float>();
            var maxAmounts = new Dictionary<ProtoId<DamageTypePrototype>, float>();
            ComputeCombinedStats(plates, maxRatios, maxAmounts);

            var msg = new FormattedMessage();
            msg.AddMarkupOrThrow(Loc.GetString("armor-examine"));
            AppendPlateProtectionMarkup(msg, maxRatios, maxAmounts);

            _examine.AddDetailedExamineVerb(
                args,
                ent.Comp,
                msg,
                Loc.GetString("armor-examinable-verb-text"),
                "/Textures/Interface/VerbIcons/dot.svg.192dpi.png",
                Loc.GetString("armor-examinable-verb-message"));
        }

        if (!_clothingSpeedQuery.HasComp(ent.Owner))
        {
            var walkMod = 1f;
            var sprintMod = 1f;
            for (var i = 0; i < plates.Count; i++)
            {
                walkMod *= plates[i].Comp.WalkSpeedModifier;
                sprintMod *= plates[i].Comp.SprintSpeedModifier;
            }

            if (_clothingSpeed.BuildSpeedExamineMessage(walkMod, sprintMod) is { } speedMsg)
            {
                _examine.AddDetailedExamineVerb(
                    args,
                    ent.Comp,
                    speedMsg,
                    Loc.GetString("clothing-speed-examinable-verb-text"),
                    "/Textures/Interface/VerbIcons/outfit.svg.192dpi.png",
                    Loc.GetString("clothing-speed-examinable-verb-message"));
            }
        }
    }

    private void OnPlateVerbExamine(Entity<ArmorPlateItemComponent> ent, ref GetVerbsEvent<ExamineVerb> args)
    {
        if (!args.CanInteract || !args.CanAccess)
            return;

        if (ent.Comp.ShowArmorOnExamine)
        {
            var msg = new FormattedMessage();
            msg.AddMarkupOrThrow(Loc.GetString("armor-examine"));
            AppendPlateProtectionMarkup(msg, ent.Comp.AbsorptionRatios, ent.Comp.AbsorptionAmount);

            _examine.AddDetailedExamineVerb(
                args,
                ent.Comp,
                msg,
                Loc.GetString("armor-examinable-verb-text"),
                "/Textures/Interface/VerbIcons/dot.svg.192dpi.png",
                Loc.GetString("armor-examinable-verb-message"));
        }

        if (_clothingSpeed.BuildSpeedExamineMessage(ent.Comp.WalkSpeedModifier, ent.Comp.SprintSpeedModifier) is { } speedMsg)
        {
            _examine.AddDetailedExamineVerb(
                args,
                ent.Comp,
                speedMsg,
                Loc.GetString("clothing-speed-examinable-verb-text"),
                "/Textures/Interface/VerbIcons/outfit.svg.192dpi.png",
                Loc.GetString("clothing-speed-examinable-verb-message"));
        }
    }

    /// <summary>
    /// Применяет максимальную защиту между бронёй одежды и вложенными пластинами, списывая прочность пластин за дополнительно поглощённый урон.
    /// </summary>
    public bool TryApplyCombinedArmorDamage(EntityUid clothingUid, DamageModifierSet baseModifiers, DamageModifyEvent args)
    {
        if (!_clothingQuery.TryComp(clothingUid, out var clothing) || clothing.InSlotFlag is not { } inSlot)
            return false;

        var plates = new List<Entity<ArmorPlateItemComponent>>();
        CollectActivePlates(clothingUid, inSlot, plates);
        if (plates.Count == 0)
            return false;

        var maxRatios = new Dictionary<ProtoId<DamageTypePrototype>, float>();
        var maxAmounts = new Dictionary<ProtoId<DamageTypePrototype>, float>();
        ComputeCombinedStats(plates, maxRatios, maxAmounts);

        var effectiveModifiers = new DamageModifierSet
        {
            Coefficients = new(baseModifiers.Coefficients),
            FlatReductions = new(baseModifiers.FlatReductions),
        };

        foreach (var (type, rawCoeff) in maxRatios)
        {
            var coefficient = Math.Clamp(rawCoeff, 0f, 1f);
            if (coefficient >= 1f)
                continue;

            if (!effectiveModifiers.Coefficients.TryGetValue(type, out var existing) || coefficient < existing)
                effectiveModifiers.Coefficients[type] = coefficient;
        }

        foreach (var (type, amount) in maxAmounts)
        {
            if (amount <= 0f)
                continue;

            if (!effectiveModifiers.FlatReductions.TryGetValue(type, out var existing) || amount > existing)
                effectiveModifiers.FlatReductions[type] = amount;
        }

        var suitOnlyDamage = DamageSpecifier.ApplyModifierSet(args.Damage, baseModifiers);
        var effectiveDamage = DamageSpecifier.ApplyModifierSet(args.Damage, effectiveModifiers);

        var intendedPlateAbsorbed = new DamageSpecifier();
        foreach (var (type, suitVal) in suitOnlyDamage.DamageDict)
        {
            if (suitVal <= FixedPoint2.Zero)
                continue;

            var effVal = effectiveDamage.DamageDict.GetValueOrDefault(type);
            var extraAbsorbed = suitVal - effVal;
            if (extraAbsorbed > FixedPoint2.Zero)
                intendedPlateAbsorbed.DamageDict[type] = extraAbsorbed;
        }

        if (intendedPlateAbsorbed.Empty)
        {
            args.Damage = suitOnlyDamage;
            return true;
        }

        var actuallyAbsorbed = DistributeDamageToPlates(plates, intendedPlateAbsorbed, args.Origin);

        var finalDamage = new DamageSpecifier();
        finalDamage.DamageDict.EnsureCapacity(suitOnlyDamage.DamageDict.Count);

        foreach (var (type, suitVal) in suitOnlyDamage.DamageDict)
        {
            var adjusted = suitVal;
            if (actuallyAbsorbed.DamageDict.TryGetValue(type, out var absorbed))
            {
                adjusted -= absorbed;
                if (adjusted <= FixedPoint2.Zero)
                    continue;
            }

            if (adjusted != FixedPoint2.Zero)
                finalDamage.DamageDict[type] = adjusted;
        }

        args.Damage = finalDamage;
        return true;
    }

    /// <summary>
    /// Проверяет, можно ли быстро вставить бронепластину в надетую на пользователя одежду.
    /// </summary>
    public bool CanQuickEquipPlate(
        Entity<ArmorPlateItemComponent> plate,
        EntityUid user,
        out EntityUid targetClothing,
        out ItemSlot? targetSlot)
    {
        targetClothing = default;
        targetSlot = null;

        if (!plate.Comp.QuickEquip || plate.Comp.AllowedSlots == SlotFlags.NONE)
            return false;

        if (!_inventoryQuery.TryComp(user, out var inventory))
            return false;

        if (!_hands.CanDrop(user, plate.Owner))
            return false;

        // Сначала проверяем верхнюю одежду (бронежилеты, плащи, куртки), затем остальные разрешённые слоты.
        var outerSlot = plate.Comp.AllowedSlots & SlotFlags.OUTERCLOTHING;
        if (outerSlot != SlotFlags.NONE &&
            TryFindQuickEquipTarget(inventory, outerSlot, plate.Owner, user, out targetClothing, out targetSlot))
        {
            return true;
        }

        var remainingSlots = plate.Comp.AllowedSlots & ~SlotFlags.OUTERCLOTHING;
        if (remainingSlots != SlotFlags.NONE &&
            TryFindQuickEquipTarget(inventory, remainingSlots, plate.Owner, user, out targetClothing, out targetSlot))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Пытается быстро вставить бронепластину в свободную ячейку надетой одежды пользователя.
    /// </summary>
    public bool TryQuickEquipPlate(Entity<ArmorPlateItemComponent> plate, EntityUid user)
    {
        if (!CanQuickEquipPlate(plate, user, out var targetClothing, out var targetSlot))
            return false;

        if (targetSlot != null)
            return _itemSlots.TryInsert(targetClothing, targetSlot, plate.Owner, user);

        return _storage.Insert(targetClothing, plate.Owner, out _, user: user, playSound: true);
    }

    /// <summary>
    /// Вычисляет итоговые максимальные значения поглощения для всех переданных пластин.
    /// </summary>
    public void ComputeCombinedStats(
        IReadOnlyList<Entity<ArmorPlateItemComponent>> plates,
        Dictionary<ProtoId<DamageTypePrototype>, float> maxRatios,
        Dictionary<ProtoId<DamageTypePrototype>, float> maxAmounts)
    {
        maxRatios.Clear();
        maxAmounts.Clear();

        for (var i = 0; i < plates.Count; i++)
        {
            var plate = plates[i].Comp;

            foreach (var (type, coefficient) in plate.AbsorptionRatios)
            {
                // Как в ванильной броне: меньший коэффициент означает более сильное снижение урона.
                if (!maxRatios.TryGetValue(type, out var current) || coefficient < current)
                    maxRatios[type] = coefficient;
            }

            foreach (var (type, amount) in plate.AbsorptionAmount)
            {
                if (!maxAmounts.TryGetValue(type, out var current) || amount > current)
                    maxAmounts[type] = amount;
            }
        }
    }

    /// <summary>
    /// Собирает активные бронепластины из прямых контейнеров одежды, подходящие для указанных слотов.
    /// </summary>
    private void CollectActivePlates(EntityUid clothingUid, SlotFlags slotFlags, List<Entity<ArmorPlateItemComponent>> results)
    {
        if (slotFlags == SlotFlags.NONE || !_containerManagerQuery.TryComp(clothingUid, out var containerManager))
            return;

        foreach (var container in containerManager.Containers.Values)
        {
            var contained = container.ContainedEntities;
            for (var i = 0; i < contained.Count; i++)
            {
                var item = contained[i];
                if (TerminatingOrDeleted(item) || !_plateQuery.TryComp(item, out var plate))
                    continue;

                if ((plate.AllowedSlots & slotFlags) == SlotFlags.NONE)
                    continue;

                if (_damageableQuery.TryComp(item, out var damageable))
                {
                    if (_damageable.GetTotalDamage((item, damageable)) >= plate.MaxDurability)
                        continue;
                }

                results.Add((item, plate));
            }
        }
    }

    /// <summary>
    /// Распределяет поглощённый урон по пластинам последовательно: при разрушении одной пластины избыток переносится на следующие.
    /// </summary>
    private DamageSpecifier DistributeDamageToPlates(
        List<Entity<ArmorPlateItemComponent>> plates,
        DamageSpecifier intendedAbsorbed,
        EntityUid? origin)
    {
        var remaining = new DamageSpecifier(intendedAbsorbed);
        var actuallyAbsorbed = new DamageSpecifier();

        for (var i = 0; i < plates.Count; i++)
        {
            var remainingTotal = remaining.GetTotal();
            if (remainingTotal <= FixedPoint2.Zero)
                break;

            var (plateUid, plateComp) = plates[i];
            if (TerminatingOrDeleted(plateUid))
                continue;

            if (!_damageableQuery.TryComp(plateUid, out var plateDamageable))
            {
                AddDamage(actuallyAbsorbed, remaining);
                remaining.DamageDict.Clear();
                break;
            }

            var currentDamage = _damageable.GetTotalDamage((plateUid, plateDamageable));
            var remainingDurability = plateComp.MaxDurability - currentDamage;
            if (remainingDurability <= FixedPoint2.Zero)
                continue;

            if (remainingTotal <= remainingDurability)
            {
                _damageable.TryChangeDamage(
                    (plateUid, plateDamageable),
                    remaining,
                    ignoreResistances: true,
                    interruptsDoAfters: false,
                    origin: origin);

                AddDamage(actuallyAbsorbed, remaining);
                remaining.DamageDict.Clear();
                break;
            }

            // Пластина принимает ровно остаток своей прочности и ломается, а избыточный урон идёт дальше.
            var damageForPlate = ScaleDamageToTotal(remaining, remainingDurability);
            _damageable.TryChangeDamage(
                (plateUid, plateDamageable),
                damageForPlate,
                ignoreResistances: true,
                interruptsDoAfters: false,
                origin: origin);

            AddDamage(actuallyAbsorbed, damageForPlate);
            SubtractDamage(remaining, damageForPlate);
        }

        return actuallyAbsorbed;
    }

    private bool TryFindQuickEquipTarget(
        InventoryComponent inventory,
        SlotFlags slots,
        EntityUid plateUid,
        EntityUid user,
        out EntityUid targetClothing,
        out ItemSlot? targetSlot)
    {
        targetClothing = default;
        targetSlot = null;

        var enumerator = new InventorySystem.InventorySlotEnumerator(inventory, slots);
        while (enumerator.NextItem(out var clothingUid))
        {
            if (_itemSlotsQuery.TryComp(clothingUid, out var itemSlots))
            {
                foreach (var slot in itemSlots.Slots.Values)
                {
                    if (slot.HasItem)
                        continue;

                    if (_itemSlots.CanInsert(clothingUid, slot, plateUid, user))
                    {
                        targetClothing = clothingUid;
                        targetSlot = slot;
                        return true;
                    }
                }
            }

            if (_storageQuery.TryComp(clothingUid, out var storage) &&
                _storage.CanInsert(clothingUid, plateUid, out _, storage))
            {
                targetClothing = clothingUid;
                return true;
            }
        }

        return false;
    }

    private void RefreshWearerSpeed(EntityUid clothingUid)
    {
        if (_container.TryGetContainingContainer((clothingUid, null, null), out var parentContainer))
            _movementSpeed.RefreshMovementSpeedModifiers(parentContainer.Owner);
    }

    private bool IsMaskToggled(EntityUid uid)
    {
        return _maskQuery.TryComp(uid, out var mask) && mask.IsToggled;
    }

    private static DamageSpecifier ScaleDamageToTotal(DamageSpecifier source, FixedPoint2 targetTotal)
    {
        var result = new DamageSpecifier();
        var sourceTotal = source.GetTotal();
        if (sourceTotal <= FixedPoint2.Zero || targetTotal <= FixedPoint2.Zero)
            return result;

        var scale = targetTotal.Float() / sourceTotal.Float();
        var sum = FixedPoint2.Zero;

        foreach (var (type, value) in source.DamageDict)
        {
            if (value <= FixedPoint2.Zero)
                continue;

            var scaled = FixedPoint2.Clamp(FixedPoint2.New(value.Float() * scale), FixedPoint2.Zero, value);
            if (scaled > FixedPoint2.Zero)
            {
                result.DamageDict[type] = scaled;
                sum += scaled;
            }
        }

        // Компенсируем погрешность округления FixedPoint2, чтобы сумма точно равнялась остатку прочности пластины.
        var diff = targetTotal - sum;
        if (diff > FixedPoint2.Zero)
        {
            foreach (var (type, value) in source.DamageDict)
            {
                if (diff <= FixedPoint2.Zero)
                    break;

                result.DamageDict.TryGetValue(type, out var current);
                var capacity = value - current;
                if (capacity <= FixedPoint2.Zero)
                    continue;

                var add = FixedPoint2.Min(diff, capacity);
                result.DamageDict[type] = current + add;
                diff -= add;
            }
        }
        else if (diff < FixedPoint2.Zero)
        {
            var excess = -diff;
            var keys = new List<ProtoId<DamageTypePrototype>>(result.DamageDict.Keys);
            for (var i = 0; i < keys.Count && excess > FixedPoint2.Zero; i++)
            {
                var type = keys[i];
                var current = result.DamageDict[type];
                var sub = FixedPoint2.Min(excess, current);
                var updated = current - sub;
                if (updated <= FixedPoint2.Zero)
                    result.DamageDict.Remove(type);
                else
                    result.DamageDict[type] = updated;

                excess -= sub;
            }
        }

        return result;
    }

    private static void AddDamage(DamageSpecifier target, DamageSpecifier addition)
    {
        foreach (var (type, value) in addition.DamageDict)
        {
            if (value <= FixedPoint2.Zero)
                continue;

            target.DamageDict[type] = target.DamageDict.TryGetValue(type, out var existing)
                ? existing + value
                : value;
        }
    }

    private static void SubtractDamage(DamageSpecifier target, DamageSpecifier subtraction)
    {
        foreach (var (type, value) in subtraction.DamageDict)
        {
            if (!target.DamageDict.TryGetValue(type, out var existing))
                continue;

            var remaining = existing - value;
            if (remaining <= FixedPoint2.Zero)
                target.DamageDict.Remove(type);
            else
                target.DamageDict[type] = remaining;
        }
    }

    private void AppendPlateProtectionMarkup(
        FormattedMessage msg,
        Dictionary<ProtoId<DamageTypePrototype>, float> ratios,
        Dictionary<ProtoId<DamageTypePrototype>, float> amounts)
    {
        foreach (var (type, rawCoeff) in ratios)
        {
            var coefficient = Math.Clamp(rawCoeff, 0f, 1f);
            if (coefficient >= 1f)
                continue;

            msg.PushNewline();
            var armorType = Loc.GetString("armor-damage-type-" + type.Id.ToLower());
            msg.AddMarkupOrThrow(Loc.GetString(
                "armor-coefficient-value",
                ("type", armorType),
                ("value", MathF.Round((1f - coefficient) * 100f, 1))));
        }

        foreach (var (type, amount) in amounts)
        {
            if (amount <= 0f)
                continue;

            msg.PushNewline();
            var armorType = Loc.GetString("armor-damage-type-" + type.Id.ToLower());
            msg.AddMarkupOrThrow(Loc.GetString(
                "armor-reduction-value",
                ("type", armorType),
                ("value", amount)));
        }
    }
}
