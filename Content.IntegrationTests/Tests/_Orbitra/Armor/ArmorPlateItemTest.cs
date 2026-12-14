using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.Shared._Orbitra.Armor;
using Content.Shared.Armor;
using Content.Shared.Clothing;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Movement.Components;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Verbs;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Orbitra.Armor;

[TestFixture]
public sealed class ArmorPlateItemTest : GameTest
{
    private static readonly ProtoId<DamageTypePrototype> BluntDamage = "Blunt";
    private static readonly ProtoId<DamageTypePrototype> SlashDamage = "Slash";
    private static readonly ProtoId<DamageTypePrototype> PiercingDamage = "Piercing";

    [TestPrototypes]
    private const string Prototypes = @"
- type: entity
  parent: ClothingOuterStorageBase
  id: TestPlateCarrierVest
  name: test plate carrier vest
  components:
  - type: Sprite
    sprite: Clothing/OuterClothing/Armor/security.rsi
  - type: Storage
    grid:
    - 0,0,3,1
    maxItemSize: Small

- type: entity
  parent: TestPlateCarrierVest
  id: TestArmoredPlateCarrierVest
  name: test armored plate carrier vest
  components:
  - type: Armor
    modifiers:
      coefficients:
        Blunt: 0.8
        Slash: 0.5
        Heat: 0.9
      flatReductions:
        Blunt: 2
        Slash: 10

- type: entity
  parent: BaseArmorPlate
  id: TestArmorPlateBluntSlash
  name: test blunt/slash plate
  components:
  - type: Sprite
    sprite: _Orbitra/Clothing/OuterClothing/Armor/armor_plates.rsi
    state: blunt_slash
  - type: ArmorPlateItem
    maxDurability: 100
    walkSpeedModifier: 0.95
    sprintSpeedModifier: 0.95
    absorptionRatios:
      Blunt: 0.7
      Slash: 0.7
    absorptionAmount:
      Blunt: 8
      Slash: 8
      Piercing: 2
  - type: Destructible
    thresholds:
    - trigger:
        !type:DamageTrigger
        damage: 100
      behaviors:
      - !type:DoActsBehavior
        acts: [ Destruction ]

- type: entity
  parent: BaseArmorPlate
  id: TestArmorPlatePierce
  name: test pierce plate
  components:
  - type: Sprite
    sprite: _Orbitra/Clothing/OuterClothing/Armor/armor_plates.rsi
    state: pierce
  - type: ArmorPlateItem
    maxDurability: 100
    walkSpeedModifier: 0.95
    sprintSpeedModifier: 0.95
    absorptionRatios:
      Piercing: 0.7
    absorptionAmount:
      Blunt: 4
      Slash: 4
      Piercing: 12
  - type: Destructible
    thresholds:
    - trigger:
        !type:DamageTrigger
        damage: 100
      behaviors:
      - !type:DoActsBehavior
        acts: [ Destruction ]
";

    [Test]
    public async Task SinglePlateProtectsAndModifiesSpeed()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid mob = default;
        EntityUid vest = default;
        EntityUid plate = default;
        var baseWalkSpeed = 0f;
        var baseSprintSpeed = 0f;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var inventory = server.System<InventorySystem>();
            var storage = server.System<SharedStorageSystem>();

            mob = entMan.SpawnEntity("MobHuman", map.GridCoords);
            vest = entMan.SpawnEntity("TestPlateCarrierVest", map.GridCoords);
            plate = entMan.SpawnEntity("TestArmorPlateBluntSlash", map.GridCoords);

            Assert.That(inventory.TryEquip(mob, vest, "outerClothing", force: true), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var storage = server.System<SharedStorageSystem>();
            var speed = entMan.GetComponent<MovementSpeedModifierComponent>(mob);

            baseWalkSpeed = speed.CurrentWalkSpeed;
            baseSprintSpeed = speed.CurrentSprintSpeed;

            Assert.That(storage.Insert(vest, plate, out _), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            var speed = entMan.GetComponent<MovementSpeedModifierComponent>(mob);
            Assert.That(speed.CurrentWalkSpeed, Is.EqualTo(baseWalkSpeed * 0.95f).Within(0.01f));
            Assert.That(speed.CurrentSprintSpeed, Is.EqualTo(baseSprintSpeed * 0.95f).Within(0.01f));
        });

        await server.WaitPost(() =>
        {
            var damageable = server.System<DamageableSystem>();
            // 18 Blunt -> (18 - 8) * 0.7 = 7 носителю (снижение на 30%), 11 пластине.
            damageable.TryChangeDamage(mob, new DamageSpecifier { DamageDict = { [BluntDamage] = 18 } });
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var damageable = server.System<DamageableSystem>();
            Assert.That(damageable.GetTotalDamage(mob), Is.EqualTo(FixedPoint2.New(7)));
            Assert.That(damageable.GetTotalDamage(plate), Is.EqualTo(FixedPoint2.New(11)));
        });
    }

    [Test]
    public async Task MultipleIdenticalPlatesDoNotStackAndOverflowToNextPlate()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid mob = default;
        EntityUid vest = default;
        EntityUid plate1 = default;
        EntityUid plate2 = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var inventory = server.System<InventorySystem>();
            var storage = server.System<SharedStorageSystem>();

            mob = entMan.SpawnEntity("MobHuman", map.GridCoords);
            vest = entMan.SpawnEntity("TestPlateCarrierVest", map.GridCoords);
            plate1 = entMan.SpawnEntity("TestArmorPlateBluntSlash", map.GridCoords);
            plate2 = entMan.SpawnEntity("TestArmorPlateBluntSlash", map.GridCoords);

            Assert.That(inventory.TryEquip(mob, vest, "outerClothing", force: true), Is.True);
            Assert.That(storage.Insert(vest, plate1, out _), Is.True);
            Assert.That(storage.Insert(vest, plate2, out _), Is.True);
        });

        await Pair.RunTicksSync(2);

        // 9 ударов по 18 Blunt -> каждый даёт (18 - 8) * 0.7 = 7 урона носителю и 11 урона первой пластине (всего 99/100).
        await server.WaitPost(() =>
        {
            var damageable = server.System<DamageableSystem>();
            for (var i = 0; i < 9; i++)
            {
                damageable.TryChangeDamage(mob, new DamageSpecifier { DamageDict = { [BluntDamage] = 18 } });
            }
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var damageable = server.System<DamageableSystem>();
            Assert.That(damageable.GetTotalDamage(mob), Is.EqualTo(FixedPoint2.New(63)));
            Assert.That(server.EntMan.EntityExists(plate1), Is.True);
            Assert.That(server.EntMan.EntityExists(plate2), Is.True);
            Assert.That(damageable.GetTotalDamage(plate1), Is.EqualTo(FixedPoint2.New(99)));
            Assert.That(damageable.GetTotalDamage(plate2), Is.EqualTo(FixedPoint2.Zero));
        });

        // 10-й удар на 18 Blunt (11 поглощённого урона):
        // первая пластина принимает оставшийся 1 (100/100) и ломается, избыток 10 переходит на вторую пластину.
        await server.WaitPost(() =>
        {
            var damageable = server.System<DamageableSystem>();
            damageable.TryChangeDamage(mob, new DamageSpecifier { DamageDict = { [BluntDamage] = 18 } });
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var damageable = server.System<DamageableSystem>();
            Assert.That(damageable.GetTotalDamage(mob), Is.EqualTo(FixedPoint2.New(70)));
            Assert.That(server.EntMan.EntityExists(plate1), Is.False);
            Assert.That(server.EntMan.EntityExists(plate2), Is.True);
            Assert.That(damageable.GetTotalDamage(plate2), Is.EqualTo(FixedPoint2.New(10)));
        });
    }

    [Test]
    public async Task DifferentPlatesUseMaximumAbsorptionRatiosAndAmounts()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid mob = default;
        EntityUid vest = default;
        EntityUid bluntSlashPlate = default;
        EntityUid piercePlate = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var inventory = server.System<InventorySystem>();
            var storage = server.System<SharedStorageSystem>();

            mob = entMan.SpawnEntity("MobHuman", map.GridCoords);
            vest = entMan.SpawnEntity("TestPlateCarrierVest", map.GridCoords);
            bluntSlashPlate = entMan.SpawnEntity("TestArmorPlateBluntSlash", map.GridCoords);
            piercePlate = entMan.SpawnEntity("TestArmorPlatePierce", map.GridCoords);

            Assert.That(inventory.TryEquip(mob, vest, "outerClothing", force: true), Is.True);
            Assert.That(storage.Insert(vest, bluntSlashPlate, out _), Is.True);
            Assert.That(storage.Insert(vest, piercePlate, out _), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var plateSystem = server.System<ArmorPlateItemSystem>();
            var entMan = server.EntMan;

            var maxRatios = new Dictionary<ProtoId<DamageTypePrototype>, float>();
            var maxAmounts = new Dictionary<ProtoId<DamageTypePrototype>, float>();
            plateSystem.ComputeCombinedStats(
                [
                    (bluntSlashPlate, entMan.GetComponent<ArmorPlateItemComponent>(bluntSlashPlate)),
                    (piercePlate, entMan.GetComponent<ArmorPlateItemComponent>(piercePlate))
                ],
                maxRatios,
                maxAmounts);

            Assert.That(maxAmounts[BluntDamage], Is.EqualTo(8f));
            Assert.That(maxAmounts[SlashDamage], Is.EqualTo(8f));
            Assert.That(maxAmounts[PiercingDamage], Is.EqualTo(12f));
            Assert.That(maxRatios[BluntDamage], Is.EqualTo(0.7f));
            Assert.That(maxRatios[SlashDamage], Is.EqualTo(0.7f));
            Assert.That(maxRatios[PiercingDamage], Is.EqualTo(0.7f));
        });

        // Проверяем реальное поглощение по всем трём типам урона:
        // Blunt: 18 -> (18 - 8) * 0.7 = 7; Slash: 18 -> 7; Piercing: 22 -> (22 - 12) * 0.7 = 7.
        await server.WaitPost(() =>
        {
            var damageable = server.System<DamageableSystem>();
            damageable.TryChangeDamage(mob, new DamageSpecifier
            {
                DamageDict =
                {
                    [BluntDamage] = 18,
                    [SlashDamage] = 18,
                    [PiercingDamage] = 22
                }
            });
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var damageable = server.System<DamageableSystem>();
            var comp = server.EntMan.GetComponent<DamageableComponent>(mob);
            Assert.That(damageable.GetTotalDamage((mob, comp)), Is.EqualTo(FixedPoint2.New(21)));
        });
    }

    [Test]
    public async Task PlateInBackpackDoesNotProtectWearer()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid mob = default;
        EntityUid backpack = default;
        EntityUid plate = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var inventory = server.System<InventorySystem>();
            var storage = server.System<SharedStorageSystem>();

            mob = entMan.SpawnEntity("MobHuman", map.GridCoords);
            backpack = entMan.SpawnEntity("ClothingBackpack", map.GridCoords);
            plate = entMan.SpawnEntity("ArmorPlateBluntSlash", map.GridCoords);

            Assert.That(inventory.TryEquip(mob, backpack, "back", force: true), Is.True);
            Assert.That(storage.Insert(backpack, plate, out _), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitPost(() =>
        {
            var damageable = server.System<DamageableSystem>();
            damageable.TryChangeDamage(mob, new DamageSpecifier { DamageDict = { [BluntDamage] = 18 } });
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var damageable = server.System<DamageableSystem>();
            Assert.That(damageable.GetTotalDamage(mob), Is.EqualTo(FixedPoint2.New(18)));
            Assert.That(damageable.GetTotalDamage(plate), Is.EqualTo(FixedPoint2.Zero));
        });
    }

    [Test]
    public async Task ExamineMergesArmorAndPlateProtectionWithoutDuplicates()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid mob = default;
        EntityUid vest = default;
        EntityUid plate = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var inventory = server.System<InventorySystem>();
            var storage = server.System<SharedStorageSystem>();

            mob = entMan.SpawnEntity("MobHuman", map.GridCoords);
            vest = entMan.SpawnEntity("TestArmoredPlateCarrierVest", map.GridCoords);
            plate = entMan.SpawnEntity("TestArmorPlateBluntSlash", map.GridCoords);

            Assert.That(inventory.TryEquip(mob, vest, "outerClothing", force: true), Is.True);
            Assert.That(storage.Insert(vest, plate, out _), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            var armor = entMan.GetComponent<ArmorComponent>(vest);

            var merged = new DamageModifierSet
            {
                Coefficients = new(armor.Modifiers.Coefficients),
                FlatReductions = new(armor.Modifiers.FlatReductions),
            };
            var ev = new ModifyArmorExamineEvent(merged);
            entMan.EventBus.RaiseLocalEvent(vest, ref ev);

            // Максимальная защита между костюмом и пластиной (без суммирования):
            // Blunt: 0.7 (30%) лучше 0.8 (20%) -> 0.7; Slash: 0.5 (50%) лучше 0.7 (30%) -> 0.5; Heat: 0.9 сохраняется.
            Assert.That(ev.Modifiers.Coefficients[BluntDamage], Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(ev.Modifiers.Coefficients[SlashDamage], Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(ev.Modifiers.Coefficients["Heat"], Is.EqualTo(0.9f).Within(0.001f));

            // Плоское поглощение берётся по максимуму: Blunt max(2, 8) = 8, Slash max(10, 8) = 10, Piercing = 2.
            Assert.That(ev.Modifiers.FlatReductions[BluntDamage], Is.EqualTo(8f).Within(0.001f));
            Assert.That(ev.Modifiers.FlatReductions[SlashDamage], Is.EqualTo(10f).Within(0.001f));
            Assert.That(ev.Modifiers.FlatReductions[PiercingDamage], Is.EqualTo(2f).Within(0.001f));

            // Проверяем отображение изменения скорости у самой пластины и у одежды с пластиной.
            var speedEv = new ModifyClothingSpeedExamineEvent(0.9f, 0.9f);
            entMan.EventBus.RaiseLocalEvent(vest, ref speedEv);
            Assert.That(speedEv.WalkModifier, Is.EqualTo(0.9f * 0.95f).Within(0.001f));
            Assert.That(speedEv.SprintModifier, Is.EqualTo(0.9f * 0.95f).Within(0.001f));

            var verbs = server.System<SharedVerbSystem>().GetLocalVerbs(vest, mob, typeof(ExamineVerb));
            Assert.That(verbs.Count, Is.GreaterThanOrEqualTo(2));
        });

        // Проверяем реальный урон с максимальной защитой без суммирования:
        // Blunt 18 -> (18 - 8) * 0.7 = 7 (костюм сам дал бы (18 - 2) * 0.8 = 12.8 -> пластина берёт 5.8).
        // Slash 20 -> (20 - 10) * 0.5 = 5 (костюм лучше пластины -> пластина берёт 0).
        await server.WaitPost(() =>
        {
            var damageable = server.System<DamageableSystem>();
            damageable.TryChangeDamage(mob, new DamageSpecifier
            {
                DamageDict =
                {
                    [BluntDamage] = 18,
                    [SlashDamage] = 20,
                }
            });
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var damageable = server.System<DamageableSystem>();
            Assert.That(damageable.GetTotalDamage(mob), Is.EqualTo(FixedPoint2.New(12)));
            Assert.That(damageable.GetTotalDamage(plate), Is.EqualTo(FixedPoint2.New(5.8f)));
        });
    }

    [Test]
    public async Task UseInHandQuickEquipsPlateIntoWornClothingWhenSpaceAvailable()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid mob = default;
        EntityUid vest = default;
        EntityUid plate1 = default;
        EntityUid plate2 = default;
        EntityUid plate3 = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var inventory = server.System<InventorySystem>();
            var hands = server.System<SharedHandsSystem>();

            mob = entMan.SpawnEntity("MobHuman", map.GridCoords);
            vest = entMan.SpawnEntity("TestPlateCarrierVest", map.GridCoords);
            plate1 = entMan.SpawnEntity("ArmorPlateBluntSlash", map.GridCoords);
            plate2 = entMan.SpawnEntity("ArmorPlatePierce", map.GridCoords);
            plate3 = entMan.SpawnEntity("ArmorPlateBluntSlash", map.GridCoords);

            Assert.That(inventory.TryEquip(mob, vest, "outerClothing", force: true), Is.True);
            Assert.That(hands.TryPickupAnyHand(mob, plate1), Is.True);

            var ev1 = new UseInHandEvent(mob);
            entMan.EventBus.RaiseLocalEvent(plate1, ev1);
            Assert.That(ev1.Handled, Is.True);

            Assert.That(hands.TryPickupAnyHand(mob, plate2), Is.True);
            var ev2 = new UseInHandEvent(mob);
            entMan.EventBus.RaiseLocalEvent(plate2, ev2);
            Assert.That(ev2.Handled, Is.True);

            // В жилете (4x2) больше нет места для третьей пластины (2x2).
            Assert.That(hands.TryPickupAnyHand(mob, plate3), Is.True);
            var ev3 = new UseInHandEvent(mob);
            entMan.EventBus.RaiseLocalEvent(plate3, ev3);
            Assert.That(ev3.Handled, Is.False);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            var storage = entMan.GetComponent<StorageComponent>(vest);

            Assert.That(storage.Container.ContainedEntities, Does.Contain(plate1));
            Assert.That(storage.Container.ContainedEntities, Does.Contain(plate2));
            Assert.That(storage.Container.ContainedEntities, Does.Not.Contain(plate3));
        });
    }
}
