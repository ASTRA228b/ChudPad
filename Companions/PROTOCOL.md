# Optional camera link, protocol 1

This is a pad-side connection interface, not a casting implementation. ChudPad creates no spectator camera and owns no broadcast output.

A future standalone provider can locate `ChudPad.Companions.CastBridge` only when ChudPad is loaded. The delegate registration overload avoids making the provider's main assembly depend on ChudPad:

`Register(int protocol, string version, Func<string, string> exchange, Func<UnityEngine.Texture> preview)`

Use protocol 1. Successful registration returns an opaque owner token. Registration fails if another provider already owns the connection. Call `Unregister(object token)` when the provider is disabled/destroyed; another token cannot disconnect it.

Calls execute on Unity's main thread. A provider must return quickly and must not block on network or disk work. Throwing disconnects it. The pad's camera integration setting starts off and commands are unavailable until the user enables it.

Status request:

```json
{"Action":"Status"}
```

Status response example:

```json
{"Active":false,"Mode":"Chase","Target":"Player","Message":"Ready","Fov":70,"Distance":2,"Height":0.3,"Smoothing":0.5}
```

The preview delegate returns an existing texture or null. The camera provider owns that texture and all camera/render resources. ChudPad only displays it while its Cast page is in use.

Command request example:

```json
{"Action":"SetFov","Value":75,"TargetId":""}
```

Command response:

```json
{"Success":true,"Message":"FOV changed"}
```

The `CameraAction` enum lists supported protocol commands. The current pad exposes camera modes, framing controls, player navigation, shot/reset/stop controls. Additional protocol commands can be surfaced when the camera project exists and is tested.

The provider must validate requests, manage camera/input ownership, restore game state on stop and reject unavailable features. The pad does not install, download or start providers. No ChudCast project was created during pad development.

When ChudCast is created, its builds must write directly into `$(GameDir)\BepInEx\plugins\MO\`, with no configuration, framework or runtime subfolders, matching ChudPad and ChudOS.
