# ChudPad private beta checks

Beta.3: verify Align to Palm once per opening, wrist rotation, both hands, fixed VR panel height, optional world pinning, and reopening after using desktop mode. Touch the buttons with the opposite-hand finger marker without pulling the trigger. A resting finger must not repeat presses or activate a new page until withdrawn. The finger/selection pointers must have no colliders. Player selection must still work on deliberate trigger/click input and stop displaying a ray when released. Check desktop clicks and ChudCast Menu View after this change.

Position calibration: check every coarse/fine axis, live updates, selected-hand-only reset, recentering, both-hand saved values, pinned adjustments and resizing without moving the near edge into the palm. Close/reopen and restart the game; the same values must reload. Check old/malformed settings and local profile save/load. Desktop opening and its recovery access to Position must stay usable even with extreme VR rotation/offset settings. Automated checks cover bounds and disk persistence, not headset placement.

The reported room/map join-zone issue remains unconfirmed. Test ChudPad alone, before/after opening it and after explicit player selection. If joining stops, use Settings > Diagnostics > Check Join Zones and capture its read-only counts/block state. No blanket trigger-enabling or network-guard bypass is included.

This beta has not been tested in-game. The automated checker/input/geometry/bridge checks do not validate native rendering or remote-player behavior.

Hosted services: the signed production feed was verified and account/device approval was tested. Live tests passed profile roundtrips/conflicts, forbidden profile fields, host session defaults, invite reuse rejection, command idempotency/coalescing/acknowledgement, forbidden commands, closed/unknown session rejection and token revocation. Temporary records were cleaned up. Cross-account viewer/director tests require a second account; no claim of those tests is made.

New input/capture checks: open both desktop menus and verify topmost UI consumes clicks. Open ChudCast Menu View; each side should fit, track page changes and route clicks to the right plugin. Test a single available menu, neither menu open, floating-window controls, preview letterboxing, small/ultrawide windows, map changes and unloading any companion. Normal hand/desktop menu placement must remain unchanged. Check cursor restoration when closing menus, holding RMB and switching camera modes. No layer changes or capture callbacks should remain after Stop/unload.

Cloud profile checks in-game: sign in, approve only your own displayed code, load before overwriting an existing Default profile, verify volumes/hand/theme selection and sign out/restart. No notes, bookmarks, room codes or microphone names should be uploaded. The token must remain in memory only. Opening the pad makes one bounded signed-feed request; failures retain the offline database.

Known database: browse all pages and entry details, copy sources, return to the same list page, and inspect unmatched keys for players with and without markers. Verify false/empty presence markers disappear, aliases count once, unknown keys never become named detections, property changes update after a refresh, definition updates rebuild the index, and room changes clear session observations. No unmatched metadata should be written to disk or uploaded.

Platforms: check pagination, missing rigs, native platform reporting, absent/unknown native data and advertised fallbacks. Verify the source label is visible, native data wins when the sources disagree, missing data remains Unknown, and no exact headset is inferred.

Automated checks: settings bounds and persistence, theme formats, room-code validation, definition validation, marker matching, primitive metadata bounds, signed-feed verification/tampering, missing/failed providers, protocol ownership and JSON camera commands.

Live checks still required:

1. Install only ChudPad. Confirm O opens the fixed desktop pad; mouse buttons work and the pad follows the desktop camera without moving that camera.
2. Confirm the fallback window is usable if the game camera/player is not ready. Resize the game window and check clipping.
3. In VR, open with Y. Test opposite-hand pointer/trigger, swap hands, open with B, pin/unpin, close/reopen and scene changes. Check Vive controllers separately because some button mappings overlap.
4. Click every sidebar page and verify pressed feedback, theme colors and disabled buttons. Import malformed theme JSON and verify the current theme remains usable.
5. Type a room code/note with the keyboard, including the letter O; test Enter, Backspace, Escape, clipboard paste and the VR keyboard.
6. Select a player from the list and with GunLib. Confirm selecting a player cannot mute/report/tag them automatically. Test a target leaving and releasing the trigger.
7. Check native mute and voice priority. Reset audio and unload the plugin; prior microphone/voice state should be restored where the pad still owns it.
8. Test all microphone modes, device readiness and a headset microphone. The input meter must not claim a microphone is working when the game recorder is absent.
9. Open a native report confirmation, then leave/rejoin or let the target leave. Verify the report is canceled. Actual report submission requires a deliberate confirmed action.
10. Test marker results with known metadata and without matching metadata. Low FPS and unknown markers must not create a cheating verdict.
11. Test public/private room requests, favorites, session history, profiles and notes with unavailable network services. The game remains responsible for admission.
12. Test Windows media transport, valid WAV/OGG files, missing files, oversized files, repeated play/stop and plugin unload.
13. With no ChudCast installed, verify every camera command is unavailable and no camera/render texture is created by the pad. A future provider needs its own separate in-game integration tests.
14. With a configured definition feed, test valid signatures, altered payloads, redirects, oversized responses, service outage and an incompatible key. Keep the existing working set on failure.
15. Profile closed pad, open pad, player/checker refresh, gun selection and voice prioritization separately. GPU/rendering and actual idle timings have not been measured by the automated tests.
16. Start from the game's loading scene, open/close the pad, change maps and replace/switch desktop cameras. Confirm the pad and client notices remain usable and no `WorldPanel.Tick` null exceptions appear, including while the player/head/hands are temporarily unavailable.
17. Check the logo and fixed ChudPad header in both world and fallback desktop views. In a test lobby, publish known markers, inspect the player/evidence pages, test multiple aliases for one mod, page through more than four players, and point/click a player while Checker is open. Confirm it opens that player's checker evidence and that the visible list fits the content area.

Do not label live behavior as verified until these checks have been performed in the game.

Direct selection and desktop alignment: open with trigger or mouse already held and confirm no selection until release and a fresh press. Point at a player from each page; click/trigger should open details without hiding the pad. On Checker it opens evidence. Click the dock, blank card space and every button with a player behind the panel; none should select that player. Hold a panel click while moving off it and confirm no selection. Check O with XR connected uses the desktop mouse, Y/B uses the opposite hand, editing disables player aiming, and closing removes the pointer. Compare the base desktop anchor to ChudOS, resize the game, change FOV and replace the shoulder camera. Verify rounded frames, active marker and theme/pressed colors. These behaviors require live testing; automated checks cover the selection latch and desktop-fit calculations only.

Portrait layout: check all eight pages on desktop and in VR, every stacked action, the compact navigation grid, Close, long checker evidence/history and player notes, Up/Down and mouse-wheel scrolling, preserved scroll position during live updates, resets on navigation, all keyboard keys/backspace, camera preview aspect ratio, both hands and world pinning. Check desktop camera FOV/aspect changes and the portrait fallback window at small resolutions. Pure geometry checks verify bounds/overlaps but do not render the Unity interface.

Compact icon tabs: verify all eight left-side icons and captions are visible outside the panel and clickable with mouse and VR pointer, including after switching hands, themes and pages. Check the selected icon tint, pressed feedback, dynamic panel height with 0-8 actions, the keyboard's SP/Back keys and long-text scrolling. Confirm the external tabs stay on screen when moving the fallback window or changing camera FOV/window aspect. No tab should overlap a content/action control.

Separate side panel/page redesign: check the dock's frame and physical gap from the main panel, clicks on all dock buttons, paired utility controls, full-width player rows, player-list pagination and checker evidence navigation. Verify Cast with its provider absent, link disabled and link enabled; modes should remain accessible after enabling. Exercise the native report confirmation, microphone controls, room/favorite tools, media/soundboard, profiles, themes, feed configuration and reset confirmation after the visual changes. Geometry assertions do not replace these live checks.
