namespace Content.Shared._Orbitra.Grab.Events;

/// <summary>
/// Поднимается на уже тянущейся сущности перед тем, как повторное переключение тяги остановит её.
/// </summary>
[ByRefEvent]
public record struct PullToggleAttemptEvent(EntityUid Puller, bool Handled = false, bool Result = false);
