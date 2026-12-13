using Content.Shared.Polymorph;
using Robust.Shared.Prototypes;

namespace Content.Server._Orbitra.Polymorph;

[RegisterComponent]
public sealed partial class PolymorphOnUseComponent : Component
{
    [DataField(required: true)]
    public ProtoId<PolymorphPrototype> ProtoId;
}
