using Robust.Shared.Serialization;

namespace Content.Shared._Orbitra.Grab;

/// <summary>
/// Стадия силы активного захвата между удерживающим и удерживаемой сущностью.
/// </summary>
[Serializable, NetSerializable]
public enum GrabStage : byte
{
    No = 0,
    Soft = 1,
    Hard = 2,
    Suffocate = 3,
}
