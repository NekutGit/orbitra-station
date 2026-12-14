device-frequency-prototype-name-body-camera = Bodycams

ent-BaseHandheldCamera = body camera
    .desc = A wearable security bodycam that transmits live video to the surveillance network.

ent-HandheldCamera = { ent-BaseHandheldCamera }
    .suffix = HandHeld
    .desc = { ent-BaseHandheldCamera.desc }

ent-MasterHandheldCamera = master body camera
    .desc = An upgraded wearable bodycam with integrated security radio and whistle.

ent-SurveillanceCameraRouterHandheld = bodycam camera router
    .desc = A surveillance camera router dedicated to handheld bodycams.
    .suffix = Handheld
