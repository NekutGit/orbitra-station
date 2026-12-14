using Robust.Shared.GameStates;

namespace Content.Shared._Orbitra.Grab.Components;

/// <summary>
/// Позволяет сущности начинать или усиливать захват, даже если её саму уже удерживают.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class GrabWhileGrabbedComponent : Component
{
}
