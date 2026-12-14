using Content.Shared.Item;
using Content.Shared.Popups;
using Content.Shared.Radio.Components;
using Content.Shared.Radio.EntitySystems;
using Content.Shared.Verbs;

namespace Content.Shared._Orbitra.Radio;

/// <summary>
/// Добавляет раздельные действия для включения/выключения прослушивания и микрофона на всех ручных рациях и бодикамерах.
/// </summary>
public sealed partial class OrbitraRadioDeviceVerbsSystem : EntitySystem
{
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedRadioDeviceSystem _radioDevice = default!;

    private EntityQuery<ItemComponent> _itemQuery;

    public override void Initialize()
    {
        base.Initialize();

        _itemQuery = GetEntityQuery<ItemComponent>();

        SubscribeLocalEvent<RadioSpeakerComponent, GetVerbsEvent<AlternativeVerb>>(OnSpeakerGetVerbs);
        SubscribeLocalEvent<RadioMicrophoneComponent, GetVerbsEvent<AlternativeVerb>>(OnMicrophoneGetVerbs);
    }

    private void OnSpeakerGetVerbs(Entity<RadioSpeakerComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !ent.Comp.ToggleOnInteract || !_itemQuery.HasComp(ent.Owner))
            return;

        var user = args.User;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString(ent.Comp.Enabled
                ? "orbitra-radio-speaker-verb-disable"
                : "orbitra-radio-speaker-verb-enable"),
            Act = () => ToggleSpeaker(ent, user),
            Priority = 2,
        });
    }

    private void OnMicrophoneGetVerbs(Entity<RadioMicrophoneComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !ent.Comp.ToggleOnInteract || !_itemQuery.HasComp(ent.Owner))
            return;

        var user = args.User;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString(ent.Comp.Enabled
                ? "orbitra-radio-microphone-verb-disable"
                : "orbitra-radio-microphone-verb-enable"),
            Act = () => ToggleMicrophone(ent, user),
            Priority = 1,
        });
    }

    private void ToggleSpeaker(Entity<RadioSpeakerComponent> ent, EntityUid user)
    {
        _radioDevice.ToggleRadioSpeaker(ent.AsNullable(), user, quiet: true);
        _popup.PopupClient(
            Loc.GetString(ent.Comp.Enabled
                ? "orbitra-radio-speaker-popup-on"
                : "orbitra-radio-speaker-popup-off"),
            ent.Owner,
            user);
    }

    private void ToggleMicrophone(Entity<RadioMicrophoneComponent> ent, EntityUid user)
    {
        _radioDevice.ToggleRadioMicrophone(ent.AsNullable(), user, quiet: true);
        _popup.PopupClient(
            Loc.GetString(ent.Comp.Enabled
                ? "orbitra-radio-microphone-popup-on"
                : "orbitra-radio-microphone-popup-off"),
            ent.Owner,
            user);
    }
}
