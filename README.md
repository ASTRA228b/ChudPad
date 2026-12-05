# ChudPad

Standalone Gorilla Tag utility pad by Astra. [Version 0.0.2 Beta.2](https://github.com/ASTRA228b/ChudPad/releases/tag/v0.0.2-beta.2). This release can still be buggy. Placement and input changes still need in-game verification.

Companion camera: [ChudCast releases](https://github.com/ASTRA228b/ChudCast/releases).

The interface has two separate panels: a framed icon/navigation dock on the left and a compact main panel, with a visible gap between them. The dock uses original line icons, small captions and selected/pressed feedback; no icon downloads are needed. Each main page uses a short status card and paired utility buttons. Player-selection rows stay full-width, while navigation/tools beneath them share compact rows. Panel height follows the active content/actions. The checker shows three players per page, with full evidence available on selection. Long details scroll with the mouse wheel or Up/Down in VR. The keyboard and camera preview fit the panel, and the desktop fallback uses the same detached dock. The Cast page only displays applicable controls: enabling its link reveals all camera modes and tools. Existing tools, themes, rules and controls remain available.

The inspector/navigation flow was studied in LibrePad's player page and [WhoDis's tab/player interface](https://github.com/ShibaGT/WhoDis/blob/main/WhoDis/Plugin.cs), with [GorillaInfoWatch's screen descriptions](https://github.com/developer9998/GorillaInfoWatch/blob/main/README.md) as an additional reference. The portrait layout is ChudPad's own implementation; no UI bundle or external image downloading was added.

Plugin GUID: `Astra.Mods.ChudPad`.

## Beta.2 changes

- Position, rotation and size adjustments have wider limits. Per-hand calibration still saves automatically.
- The right-hand panel’s default placement moves to the other, inward side of the palm.
- Opening or recentering aligns the controls toward your head, including vertical alignment, before following the wrist.
- A high-contrast finger-contact marker appears over the menu near its surface, including the icon dock. Actual touch detection still uses the finger position.

Existing calibration stays saved. To try the new default, use Settings > Position > Reset This Hand; Recenter realigns the panel. This beta can still be buggy, and the new placement/pointer rendering needs in-game testing.

## Controls

Settings > Position adjusts the VR pad's side offset, height, distance, tilt, turn, roll and size. Use Adjust to choose a value, +/- to change it, and Fine Steps for small changes. Changes apply live and save automatically for each hand in `BepInEx/config/ChudPad/settings.json`; local profiles also include them. Recenter updates the palm alignment, while Reset This Hand restores that hand's palm-side defaults. Desktop placement is independent, so O can be used to reach these settings if the VR pad is out of reach.

- **O** opens/closes the desktop pad in front of the desktop camera. Click buttons with the mouse.
- **X** opens/closes the left-hand VR pad. If the pad is moved to the right hand, use **A**. ChudOS keeps Y.
- The VR pad uses Align to Palm: it aligns when opened and then follows wrist rotation. Touch buttons with the opposite-hand finger pointer; no trigger is needed for menu buttons. Move the pointer away before touching again. Pin To World remains optional.
- Player aiming is available whenever the pad is open. Point at a player with the opposite hand and pull its trigger, or point with the desktop mouse and left-click. The selection ray runs only while selecting, separate from the finger menu pointer. Their details open while the pad stays visible; on Checker, selection opens their evidence. No selector button, grip or RMB is required. Release the trigger/click after opening before selecting. Panel clicks cannot select players behind it.
- Type with your keyboard in an input page or use the fixed VR keyboard. O can be typed normally while editing.
- Push-to-talk/mute uses **V** or the opposite-hand primary button when that microphone mode is selected.

## Included

- Fixed Home, Lobby, Players, Checker, Audio, Media, Cast and Settings pages.
- Desktop and VR controls, hand selection, world pinning, visible pressed colors.
- Native room requests, room favorites, session room history and clipboard room codes.
- Player cards, native game-reported platform/FPS where available, voice activity, native mute/report controls, voice priority, bookmarks and local notes.
- Checker Options > Platforms lists players' reported platforms. Game-reported values take priority; a custom-property fallback is labeled advertised/unverified. Missing data stays Unknown. This does not identify an exact headset or verify physical hardware.
- Deliberate report confirmation; a player/room change cancels the pending report.
- A data-driven marker checker with explanations, sources, rule revision, local session observations and a copyable summary.
- 84 exact-property rules covering 72 mod names, a paged player list, deduplicated names and per-player evidence. Checker Options > Known Mods opens the database and its sources; Unmatched Keys shows unclassified property names for the selected player, without logging or uploading them. The indexed matcher is rebuilt only when the definition set changes. Empty, false and null presence values do not count. A marker is advertised, unverified information, not a cheating verdict or a scan of installed software. Community-listed associations remain unverified; unknown or hidden clients may not appear.
- The same embedded ChudGPT logo used by ChudOS, beside a fixed ChudPad header. The current tab name is not repeated at the top.
- Microphone selection from the game's device enumerator, mute, push-to-talk/mute, voice volume controls and restoration of changes owned by the pad.
- Windows media transport controls and a local WAV/OGG soundboard. No helper executable is launched. Rich media title/artwork integration is not included yet.
- Six built-in themes, restricted JSON theme import/export, local profiles and saved preferences. Layout and typography are fixed.
- An opt-in camera link and camera-control page. **ChudCast is not included or implemented here.** No camera is spawned by ChudPad.
- Optional HTTPS signed-definition feed with a pinned RSA public key, size limits and a verified local cache. It checks the hosted signed database once when the pad is first opened; refresh remains available manually. Service failure keeps the offline set.

## Files

Settings and local data are stored under `BepInEx/config/ChudPad`:

- `settings.json`: functional settings, private room favorites, bookmarks and local player notes.
- `theme.json`: imported custom theme.
- `Profiles/`: local settings profiles, excluding player notes, bookmarks and room codes.
- `Sounds/`: add `.wav` or `.ogg` files here. Up to 64 files; each file must be at most 25 MB.
- `definitions.signed.json`: optional verified definition cache.

Settings > Cloud Feed > Cloud Account opens browser sign-in and a cloud settings profile. Enter the displayed code on the companion site and approve it. One-hour plugin access stays in memory; no password or service key is stored in the plugin. Cloud profiles contain only allowlisted settings and theme selection. Notes, bookmarks, room codes, microphone names and presence/camera opt-ins stay local.

ChudCast's Menu View can frame ChudPad alongside ChudOS when available, and route mouse clicks to the correct menu. Normal hand/desktop placement stays unchanged. Presence, marker notices and the optional camera link still start off.

## Compatibility

These DLLs target **Gorilla Tag on Windows PC / PCVR with BepInEx 5**. A Quest or Pico headset must connect to the Windows PC game; the DLL is not a standalone-headset installation.

**Status key:** ✅ Supported target / implemented input path · ⚠️ Setup or feature restrictions · ❌ Unsupported native target · ❔ Untested.

A supported code path is not a completed hardware test. Headsets below stay untested unless a specific headset/controller setup has been verified. Compatibility can also change after game updates.

### Operating systems

| Operating system / mode | Desktop menu | PCVR menu | Tools and integrations |
| --- | :---: | :---: | --- |
| Windows 10 | ✅ Targeted | ✅ Targeted | ⚠️ Feature-dependent |
| Windows 11 | ✅ Targeted | ✅ Targeted | ⚠️ Feature-dependent |
| Linux through a Windows compatibility layer | ❔ Untested | ❔ Untested | ⚠️ Windows integrations are not verified |
| Native Linux | ❌ No native build | ❌ No native build | ❌ Not a supported target |
| Native macOS | ❌ No native build | ❌ No native build | ❌ Not a supported target |
| Standalone Quest / Pico (Android) | ❌ PC DLL only | ❌ PC DLL only | ❌ Requires the Windows PC game |

Windows media transport is Windows-specific. Microphone, checker evidence and camera-link tools depend on game data, devices or an available provider.

### Headsets and controllers

This table refers to a **Windows PCVR connection**, not standalone play. The headset name alone does not confirm its controller bindings, runtime or feature support.

| Headset | Menu | Tools | Notes |
| --- | :---: | :---: | --- |
| Oculus Rift | ❔ Untested | ❔ Untested | Verify controller bindings and PCVR runtime. |
| Oculus Rift S | ❔ Untested | ❔ Untested | Verify controller bindings and PCVR runtime. |
| Quest 1 | ❔ Untested | ❔ Untested | Windows PCVR connection required. |
| Quest 2 | ❔ Untested | ❔ Untested | Windows PCVR connection required. |
| Quest Pro | ❔ Untested | ❔ Untested | Windows PCVR connection required. |
| Quest 3 / 3S | ❔ Untested | ❔ Untested | Windows PCVR connection required. |
| Pico 4 / Pro | ❔ Untested | ❔ Untested | Windows PCVR connection and working bindings required. |
| Pico 4 Ultra | ❔ Untested | ❔ Untested | Windows PCVR connection and working bindings required. |
| Valve Index | ❔ Untested | ❔ Untested | Verify face-button bindings and PCVR runtime. |
| HTC Vive / Vive Pro / Vive Pro 2 with Wands | ⚠️ Wand Mode | ❔ Untested | Dedicated input handling exists; live hardware verification is pending. |
| HP Reverb G1 / G2 | ❔ Untested | ❔ Untested | Verify runtime availability and controller bindings. |
| Oculus Go | ❌ Not targeted | ❌ Not targeted | No standalone build or dedicated Go input support. |

Press **O** on desktop. On standard controllers, use **X** for a left-hand pad or **A** for a right-hand pad. VR opening can be disabled in Settings > Input.

For **HTC Wands**, enable **HTC Wand Mode** in Settings > Input in either companion. The right face button opens ChudPad, regardless of pad hand; ChudOS uses the left face button. Release the button after switching modes or reconnecting. This setting handles overlapping primary/secondary face-button input; it does not make every feature compatible with every controller.

To report compatibility, include the mod version, Windows version, headset, controllers, connection/runtime, and which menu or feature you tested. Do not treat a successful menu opening as confirmation that every tool works.

## Build and test

Requires the installed game's managed assemblies, BepInEx 5, and the .NET SDK. `GameDir` can be overridden on the build command.

```powershell
dotnet build ChudPad.csproj -c Release
dotnet run --project Tests/ChudPad.Tests.csproj -c Release
```

Every build writes `ChudPad.dll` directly into `$(GameDir)\BepInEx\plugins\MO\`, matching ChudOS. The default location is `C:\Program Files (x86)\Steam\steamapps\common\Gorilla Tag\BepInEx\plugins\MO\ChudPad.dll`. Close the game before rebuilding and only install one copy.

The application uses game-provided Unity, Photon, Newtonsoft and SteamVR assemblies. It has no runtime reference to ChudOS or either reference project.

Automated tests cover the pure data/bridge code; they do not simulate Unity rendering, VR tracking, audio devices, remote players or real camera providers. See `TESTING.md` for the in-game checklist.

## Source

`Libraries/InputLib.cs` and `Libraries/GunLib.cs` are adapted from ChudOS as requested. Desktop opening follows ChudOS's desktop/VR mode switching pattern with O as the desktop key. The pad and mouse aiming share the shoulder-camera lookup, with Camera.main as fallback. The desktop anchor matches ChudOS's base position (-0.12, -0.02, 0.8); the pad scales to keep its separate dock visible. No live ChudOS dependency is required. Source hashes and the exact source revision are recorded in `SOURCE-NOTICES.json`.

The pad, checker engine, fixed interface, data handling and camera connection code were written separately. LibrePad and Casting Should Be Free were behavior references, not runtime dependencies. Public marker names in the starter definitions are attributed in the data.

The available [Sakuraa Linux-port checker source](https://github.com/idiotthemodder/Sakuraa-mod-checker/blob/1836f1b60a0b7690b172a6ae7a52fe5a269b2f68/SakuraaCameraClientStandalone/KnownLists.cs) was studied for known lists, matching and unmatched-property inspection. Its original upstream source was unavailable during this review. ChudPad uses its own implementation and 45 selected exact-property associations from the [community lists](https://github.com/idiotthemodder/sakuraa-lists/tree/fd163df46de1e2aec66674b631485600ee419616). It does not import their cheat/safe classifications, broad wildcards, automatic downloads, or property logging. Every added association retains the pinned list URL in its database entry.

GPL-3.0-only. Not affiliated with Gorilla Tag or Another Axiom.

Beta.3 join-zone investigation: menu/selection pointers are collider-free meshes, and idle selection rays are disabled. Settings > Diagnostics > Check Join Zones reads active join-zone counts, native join-block state and player collider state; it does not change them. The reported room/map join issue has not yet been reproduced or confirmed fixed in-game. No game trigger is forced on and no join restriction is bypassed.

When both desktop menus are open, ChudOS fits on the left and ChudPad fits on the right with its icon dock. Close either menu to restore the other's standalone placement. Desktop keys remain H for ChudOS and O for ChudPad.

Wand compatibility: enable HTC Wand Mode in ChudOS Settings > Input or ChudPad Settings > Input. While either loaded companion enables it, the left face button opens ChudOS and the right face button opens ChudPad, independent of pad hand. Release the button after changing modes or reconnecting. Each mod saves its own switch automatically.

Settings > Input also disables VR opening for ChudPad only; O still works on desktop. Talk Input offers Auto, OppositeGrip and KeyboardOnly. Auto uses the opposite-hand grip in Wand Mode and the existing opposite-hand primary button otherwise. V remains available for microphone push-to-talk/mute. These input preferences stay local when using cloud profiles. Marker Notices, Presence and Diagnostics are under Settings > More.
