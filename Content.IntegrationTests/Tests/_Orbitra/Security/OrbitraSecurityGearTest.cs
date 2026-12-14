using System;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Power.Components;
using Content.Server.SurveillanceCamera;
using Content.Server.SurveillanceCamera.Components;
using Content.Shared.Contraband;
using Content.Shared.Cuffs;
using Content.Shared.Cuffs.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Content.Shared.Flash.Components;
using Content.Shared.Foldable;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Overlays;
using Content.Shared.Radio.Components;
using Content.Shared.StationAi;
using Content.Shared.SurveillanceCamera;
using Content.Shared.SurveillanceCamera.Components;
using Content.Shared.Verbs;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Orbitra.Security;

[TestFixture]
public sealed class OrbitraSecurityGearTest : GameTest
{
    [TestCase("ClothingShoesBootsJack")]
    [TestCase("ClothingShoesBootsCombat")]
    public async Task BootsExposeStaminaResistanceViaArmorExamineVerb(string bootsProto)
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid user = default;
        EntityUid boots = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            user = entMan.SpawnEntity("MobHuman", map.GridCoords);
            boots = entMan.SpawnEntity(bootsProto, map.GridCoords);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var verbSystem = server.System<SharedVerbSystem>();
            var verbs = verbSystem.GetLocalVerbs(boots, user, typeof(ExamineVerb));

            Assert.That(verbs, Is.Not.Empty);
        });
    }

    [Test]
    public async Task SecurityHelmetVisorTogglesFlashImmunityAndSecHud()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid helmet = default;

        await server.WaitPost(() =>
        {
            helmet = server.EntMan.SpawnEntity("ClothingHeadHelmetBasic", map.GridCoords);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            Assert.That(entMan.HasComponent<FlashImmunityComponent>(helmet), Is.False);
            Assert.That(entMan.HasComponent<ShowCriminalRecordIconsComponent>(helmet), Is.False);
            Assert.That(entMan.HasComponent<ShowJobIconsComponent>(helmet), Is.False);
            Assert.That(entMan.HasComponent<ShowMindShieldIconsComponent>(helmet), Is.False);
            Assert.That(entMan.HasComponent<ShowContrabandDetailsComponent>(helmet), Is.False);
        });

        await server.WaitPost(() =>
        {
            var foldable = server.System<FoldableSystem>();
            var comp = server.EntMan.GetComponent<FoldableComponent>(helmet);
            Assert.That(foldable.TrySetFolded(helmet, comp, true), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            Assert.That(entMan.HasComponent<FlashImmunityComponent>(helmet), Is.True);
            Assert.That(entMan.HasComponent<ShowCriminalRecordIconsComponent>(helmet), Is.True);
            Assert.That(entMan.HasComponent<ShowJobIconsComponent>(helmet), Is.True);
            Assert.That(entMan.HasComponent<ShowMindShieldIconsComponent>(helmet), Is.True);
            Assert.That(entMan.HasComponent<ShowContrabandDetailsComponent>(helmet), Is.True);
        });

        await server.WaitPost(() =>
        {
            var foldable = server.System<FoldableSystem>();
            var comp = server.EntMan.GetComponent<FoldableComponent>(helmet);
            Assert.That(foldable.TrySetFolded(helmet, comp, false), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            Assert.That(entMan.HasComponent<FlashImmunityComponent>(helmet), Is.False);
            Assert.That(entMan.HasComponent<ShowCriminalRecordIconsComponent>(helmet), Is.False);
            Assert.That(entMan.HasComponent<ShowJobIconsComponent>(helmet), Is.False);
            Assert.That(entMan.HasComponent<ShowMindShieldIconsComponent>(helmet), Is.False);
            Assert.That(entMan.HasComponent<ShowContrabandDetailsComponent>(helmet), Is.False);
        });
    }

    [Test]
    public async Task HandcuffUncuffDurationsAndDamageWithAndWithoutKey()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid prisoner = default;
        EntityUid helper = default;
        EntityUid cuffs = default;
        EntityUid key = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            prisoner = entMan.SpawnEntity("MobHuman", map.GridCoords);
            helper = entMan.SpawnEntity("MobHuman", map.GridCoords);
            cuffs = entMan.SpawnEntity("Handcuffs", map.GridCoords);
            key = entMan.SpawnEntity("OrbitraHandcuffKey", map.GridCoords);
        });

        await Pair.RunTicksSync(2);

        // Проверяем длительности: сам без ключа = 90с, другой без ключа = 60с.
        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            var cuffable = server.System<SharedCuffableSystem>();
            var handcuffComp = entMan.GetComponent<HandcuffComponent>(cuffs);

            Assert.That(cuffable.GetOrbitraUncuffDuration(prisoner, (cuffs, handcuffComp), true), Is.EqualTo(90f));
            Assert.That(cuffable.GetOrbitraUncuffDuration(helper, (cuffs, handcuffComp), false), Is.EqualTo(60f));
        });

        // 1) Заковываем заключённого и снимаем наручники с посторонней помощью БЕЗ ключа -> +5 ушибов.
        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var doAfter = server.System<SharedDoAfterSystem>();
            Assert.That(doAfter.TryStartDoAfter(new DoAfterArgs(entMan, helper, TimeSpan.Zero, new AddCuffDoAfterEvent(), cuffs, prisoner, cuffs)), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var doAfter = server.System<SharedDoAfterSystem>();
            Assert.That(doAfter.TryStartDoAfter(new DoAfterArgs(entMan, helper, TimeSpan.Zero, new UnCuffDoAfterEvent(), prisoner, prisoner, cuffs)), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var damageable = server.System<DamageableSystem>();
            Assert.That(damageable.GetTotalDamage(prisoner), Is.EqualTo(FixedPoint2.New(5)));
        });

        // 2) Берём ключ в руку: длительность становится 3.5с, снятие проходит безопасно (урон остаётся 5).
        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var cuffable = server.System<SharedCuffableSystem>();
            var hands = server.System<SharedHandsSystem>();
            var doAfter = server.System<SharedDoAfterSystem>();
            var handcuffComp = entMan.GetComponent<HandcuffComponent>(cuffs);

            Assert.That(hands.TryPickupAnyHand(helper, key), Is.True);
            Assert.That(cuffable.GetOrbitraUncuffDuration(helper, (cuffs, handcuffComp), false), Is.EqualTo(handcuffComp.UncuffTime));
            Assert.That(doAfter.TryStartDoAfter(new DoAfterArgs(entMan, helper, TimeSpan.Zero, new AddCuffDoAfterEvent(), cuffs, prisoner, cuffs)), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var doAfter = server.System<SharedDoAfterSystem>();
            Assert.That(doAfter.TryStartDoAfter(new DoAfterArgs(entMan, helper, TimeSpan.Zero, new UnCuffDoAfterEvent(), prisoner, prisoner, cuffs)), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var damageable = server.System<DamageableSystem>();
            Assert.That(damageable.GetTotalDamage(prisoner), Is.EqualTo(FixedPoint2.New(5)));
        });

        // 3) Прямой вызов Uncuff (как у импланта свободы) также не наносит дополнительного урона.
        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var doAfter = server.System<SharedDoAfterSystem>();
            Assert.That(doAfter.TryStartDoAfter(new DoAfterArgs(entMan, helper, TimeSpan.Zero, new AddCuffDoAfterEvent(), cuffs, prisoner, cuffs)), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitPost(() =>
        {
            var cuffable = server.System<SharedCuffableSystem>();
            cuffable.Uncuff(prisoner, prisoner, cuffs);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var damageable = server.System<DamageableSystem>();
            Assert.That(damageable.GetTotalDamage(prisoner), Is.EqualTo(FixedPoint2.New(5)));
        });
    }

    [TestCase("HandheldCamera")]
    [TestCase("MasterHandheldCamera")]
    public async Task BodycamSpawnsEquipsToNeckAndHasCameraVision(string bodycamProto)
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid mob = default;
        EntityUid bodycam = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var inventory = server.System<InventorySystem>();

            mob = entMan.SpawnEntity("MobHuman", map.GridCoords);
            bodycam = entMan.SpawnEntity(bodycamProto, map.GridCoords);

            Assert.That(inventory.TryEquip(mob, bodycam, "neck", force: true), Is.True);
        });

        await Pair.RunTicksSync(2);

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            Assert.That(entMan.HasComponent<StationAiVisionComponent>(bodycam), Is.True);
            Assert.That(entMan.HasComponent<SurveillanceCameraComponent>(bodycam), Is.True);
        });
    }

    [Test]
    public async Task BodycamAppearsOnCameraMonitorViaHandheldRouter()
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid actor = default;
        EntityUid monitor = default;
        EntityUid router = default;
        EntityUid bodycam = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;

            actor = entMan.SpawnEntity("MobHuman", map.GridCoords);
            monitor = entMan.SpawnEntity("ComputerSurveillanceCameraMonitor", map.GridCoords);
            router = entMan.SpawnEntity("SurveillanceCameraRouterHandheld", map.GridCoords);
            bodycam = entMan.SpawnEntity("HandheldCamera", map.GridCoords);

            entMan.GetComponent<ApcPowerReceiverComponent>(monitor).NeedsPower = false;
            entMan.GetComponent<ApcPowerReceiverComponent>(router).NeedsPower = false;
        });

        await Pair.RunTicksSync(5);

        await server.WaitPost(() =>
        {
            var msg = new SurveillanceCameraRefreshSubnetsMessage
            {
                Actor = actor,
                UiKey = SurveillanceCameraMonitorUiKey.Key,
            };
            server.EntMan.EventBus.RaiseLocalEvent(monitor, msg);
        });

        await Pair.RunTicksSync(5);

        string? subnetKey = null;
        await server.WaitPost(() =>
        {
            var monitorComp = server.EntMan.GetComponent<SurveillanceCameraMonitorComponent>(monitor);
            Assert.That(monitorComp.KnownSubnets, Is.Not.Empty);
            subnetKey = monitorComp.KnownSubnets.Keys.First();

            var msg = new SurveillanceCameraMonitorSubnetRequestMessage(subnetKey)
            {
                Actor = actor,
                UiKey = SurveillanceCameraMonitorUiKey.Key,
            };
            server.EntMan.EventBus.RaiseLocalEvent(monitor, msg);
        });

        await Pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            var monitorComp = server.EntMan.GetComponent<SurveillanceCameraMonitorComponent>(monitor);
            Assert.That(subnetKey, Is.Not.Null);
            Assert.That(monitorComp.KnownCameras, Is.Not.Empty);
        });
    }

    [TestCase("RadioHandheld")]
    [TestCase("RadioHandheldSecurity")]
    [TestCase("HandheldCamera")]
    [TestCase("MasterHandheldCamera")]
    public async Task RadioAndBodycamHaveSeparateSpeakerAndMicrophoneVerbs(string deviceProto)
    {
        var server = Pair.Server;
        var map = await Pair.CreateTestMap();

        EntityUid user = default;
        EntityUid device = default;

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            user = entMan.SpawnEntity("MobHuman", map.GridCoords);
            device = entMan.SpawnEntity(deviceProto, map.GridCoords);
        });

        await Pair.RunTicksSync(2);

        await server.WaitPost(() =>
        {
            var entMan = server.EntMan;
            var verbSys = server.System<SharedVerbSystem>();
            var speaker = entMan.GetComponent<RadioSpeakerComponent>(device);
            var mic = entMan.GetComponent<RadioMicrophoneComponent>(device);

            Assert.That(speaker.Enabled, Is.False);
            Assert.That(mic.Enabled, Is.False);

            var verbs = verbSys.GetLocalVerbs(device, user, typeof(AlternativeVerb)).ToList();
            Assert.That(verbs.Count, Is.GreaterThanOrEqualTo(2));

            // Включаем только прослушивание — микрофон остаётся выключенным.
            verbs.First(v => v.Priority == 2).Act!.Invoke();
            Assert.That(speaker.Enabled, Is.True);
            Assert.That(mic.Enabled, Is.False);

            // Включаем только микрофон — прослушивание остаётся включённым.
            verbs.First(v => v.Priority == 1).Act!.Invoke();
            Assert.That(speaker.Enabled, Is.True);
            Assert.That(mic.Enabled, Is.True);

            // Выключаем только прослушивание — микрофон остаётся включённым.
            var updatedVerbs = verbSys.GetLocalVerbs(device, user, typeof(AlternativeVerb)).ToList();
            updatedVerbs.First(v => v.Priority == 2).Act!.Invoke();
            Assert.That(speaker.Enabled, Is.False);
            Assert.That(mic.Enabled, Is.True);
        });
    }
}
