using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Orbitra.Clothing;

/// <summary>
/// Задаёт компоненты, которые автоматически добавляются предмету в сложенном/опущенном состоянии и удаляются при возврате.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class OrbitraFoldedComponentsComponent : Component
{
    /// <summary>
    /// Компоненты, активные пока сущность находится в сложенном состоянии (например, опущенный визор шлема).
    /// </summary>
    [DataField(required: true)]
    public ComponentRegistry Components = new();
}
