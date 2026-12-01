// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using ChudPad.Companions;
using ChudPad.Core;
using ChudPad.Libraries;
using GorillaNetworking;
using Photon.Pun;
using UnityEngine;
using UnityEngine.XR;
using Object = UnityEngine.Object;

namespace ChudPad.Runtime;

internal sealed partial class PadController : MonoBehaviour
{
    internal PadSettings Settings = new();
    internal PadTheme Theme = PadTheme.Builtins[0];
    internal readonly PlayerDirectory Players = new();
    internal readonly AudioControls Audio = new();
    internal readonly MediaControls Media = new();
    internal readonly DefinitionFeed Feed = new();
    internal readonly PadInput Input = new();
    internal bool Visible, DesktopMode;
    internal PadPage Page;
    internal PadView View = new();
    internal string Edit = "", Draft = "";
    internal int SelectedActor;
    private WorldPanel? world;
    private ManualLogSource log = null!;
    private float nextRefresh, nextView, messageUntil;
    private string message = "O opens ChudPad", section = "", reportUser = "", reportRoom = "";
    private int listPage, evidence, reportReason, soundIndex, favoriteIndex, castSection;
    private int microphoneIndex;
    private int databaseEntry;
    private bool playerDetails;
    private string joinZoneStatus = "";
    private string roomCode = "", profileName = "Default";
    private readonly Queue<string> roomHistory = new();
    private readonly Queue<string> notices = new();
    private string lastRoom = "";
    private PadTheme? custom;
    private string editingUser = "";
    private object? reportRoomObject;

    internal PlayerCard? Selected => Players.Find(SelectedActor);
    internal string Notice => Time.unscaledTime < messageUntil ? message : "ChudPad " + Plugin.Build + " | " + Feed.Current.Revision;
    internal bool HasNotice => Time.unscaledTime < messageUntil;
    internal bool Ready => GorillaTagger.Instance != null && VRRig.LocalRig != null;

    internal void Initialize(ManualLogSource logger)
    {
        log = logger;
        PadFiles.Root = Path.Combine(Paths.ConfigPath, "ChudPad");
        Directory.CreateDirectory(PadFiles.Root);
        try { Settings = PadFiles.Read<PadSettings>("settings.json") ?? new(); Settings.Normalize(); }
        catch { Settings = new(); log.LogWarning("Settings could not be read; using defaults."); }
        try { custom = PadFiles.Read<PadTheme>("theme.json"); if (custom?.Valid() != true) custom = null; } catch { custom = null; }
        Input.Initialize();
        AstraCompanions.WandButtons.Set("ChudPad", Settings.WandMode);
        ApplyTheme();
        Page = Settings.LastPage;
        Feed.Load(Settings);
        Media.Reload();
        GunLib.SetHand(Settings.Hand == PadHand.Right);
        world = new(this);
        PadBridge.Press = ray => world?.DesktopPress(ray) == true;
        AstraCompanions.DesktopPointer.Register("ChudPad", 50, point => Visible && DesktopMode && (world?.ContainsScreenPoint(point) == true || DesktopPointerOverPanel()));
        AstraCompanions.DesktopPanels.Register("ChudPad", () => Visible && DesktopMode && world?.Displayed == true);
        RefreshView();
    }

    private void Update()
    {
        if (log == null) return;
        ApplyDesktopCommands();
        if (Ready && world?.IsAlive != true)
        {
            world?.Dispose();
            world = new(this);
            world.RefreshPanel(View);
        }
        Input.Tick(Settings, Edit.Length > 0);
        if (Input.DesktopToggle) SwitchPad(true);
        if (Input.VrToggle) SwitchPad(false);
        HandleTyping();
        AstraCompanions.DesktopCursor.Tick(Visible && DesktopMode);
        if (Ready)
        {
            Audio.Tick(Settings, Input.Ptt, Players.Cards);
            if (Time.unscaledTime >= nextRefresh && (Visible || Settings.AnnounceClients || Audio.PriorityActor != 0 || Audio.VoiceOverride))
            {
                nextRefresh = Time.unscaledTime + 1f;
                try { RefreshPlayers(); } catch (Exception ex) { log.LogDebug("Player refresh: " + ex.GetType().Name); }
            }
        }
        if (Visible && Time.unscaledTime >= nextView) { nextView = Time.unscaledTime + .5f; RefreshView(); }
        world?.Tick(Visible && Ready);
        UpdatePlayerGun();
    }

    private void RefreshPlayers()
    {
        string current = PhotonNetwork.CurrentRoom?.Name ?? "";
        if (current != lastRoom)
        {
            if (lastRoom.Length > 0 && (roomHistory.Count == 0 || roomHistory.Last() != lastRoom)) roomHistory.Enqueue(lastRoom);
            while (roomHistory.Count > 20) roomHistory.Dequeue();
            lastRoom = current; playerDetails = false; section = ""; reportUser = ""; Edit = ""; Audio.PriorityActor = 0; Audio.RestoreVoices();
            if (Settings.SharePresence && PhotonNetwork.LocalPlayer != null)
                PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { ["chudpad.version.v1"] = Plugin.Build });
        }
        int count = Players.History.Count;
        Players.Refresh(Feed.Current);
        if (Settings.AnnounceClients && Players.History.Count > count) Toast(Players.History.Last());
        if (Selected == null) { SelectedActor = Players.Cards.FirstOrDefault(p => !p.Local)?.Actor ?? 0; playerDetails = false; }
    }

    internal void Navigate(PadPage page)
    {
        Page = page; Settings.LastPage = page; section = ""; Edit = ""; reportUser = ""; listPage = 0; selectionGate.Reset(); checkerGun = false; GunLib.Hide();
        Save(); RefreshView();
    }

    internal void Toast(string text)
    {
        message = PadSettings.Trim(text.Replace('\n', ' '), 240); messageUntil = Time.unscaledTime + 6f;
        notices.Enqueue(DateTime.Now.ToString("HH:mm:ss") + " " + message);
        while (notices.Count > 30) notices.Dequeue();
        nextView = 0;
    }

    private void Save()
    {
        try { Settings.Normalize(); AstraCompanions.WandButtons.Set("ChudPad", Settings.WandMode); PadFiles.Write("settings.json", Settings); }
        catch (Exception ex) { Toast("Settings could not be saved."); log.LogDebug(ex.GetType().Name); }
    }

    private void ApplyTheme()
    {
        Theme = Settings.Theme == "Custom" && custom != null ? custom : PadTheme.Builtins.FirstOrDefault(t => t.Name == Settings.Theme) ?? PadTheme.Builtins[0];
        InvalidateGui(); world?.Recolor();
    }

    internal void Handle(string command)
    {
        try { Execute(command); }
        catch (Exception ex) { Toast("That action could not be completed: " + ex.GetType().Name); log.LogDebug(ex.ToString()); }
        RefreshView();
    }

    private void Execute(string command)
    {
        if (command.StartsWith("database:", StringComparison.Ordinal) && int.TryParse(command.Substring(9), out int entry))
        { databaseEntry = Math.Max(0, entry); section = "database-entry"; return; }
        if (command.StartsWith("select:", StringComparison.Ordinal) && int.TryParse(command.Substring(7), out int actor))
        { SelectedActor = actor; playerDetails = true; evidence = 0; return; }
        if (command.StartsWith("check-player:", StringComparison.Ordinal) && int.TryParse(command.Substring(13), out int checkedActor) && Players.Find(checkedActor) != null)
        { SelectedActor = checkedActor; section = "evidence"; evidence = 0; return; }
        if (command.StartsWith("camera:", StringComparison.Ordinal))
        {
            if (!Settings.CameraIntegration) { Toast("Enable the camera link first."); return; }
            var parts = command.Split(':');
            if (Enum.TryParse(parts[1], out CameraAction action))
            {
                float value = parts.Length > 2 && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float n) ? n : 0;
                CastBridge.Send(action, value, Selected?.UserId ?? "", out string status); Toast(status);
            }
            return;
        }
        switch (command)
        {
            case "refresh": nextRefresh = 0; Toast("Refreshing room information."); break;
            case "players": Navigate(PadPage.Players); break;
            case "player-gun": StartPlayerGun(); break;
            case "checker": Navigate(PadPage.Checker); break;
            case "cast": Navigate(PadPage.Cast); break;
            case "settings": Navigate(PadPage.Settings); break;
            case "next": listPage++; break;
            case "prev": listPage = Math.Max(0, listPage - 1); break;
            case "list": playerDetails = false; section = ""; reportUser = ""; break;
            case "mute-self": Audio.Muted = !Audio.Muted; Toast(Audio.Muted ? "Your microphone is muted." : "Microphone mute released."); break;
            case "mic-mode": Settings.MicrophoneMode = (MicMode)(((int)Settings.MicrophoneMode + 1) % 3); Save(); break;
            case "mute-player": ToggleMute(); break;
            case "priority": Audio.PriorityActor = Audio.PriorityActor == SelectedActor ? 0 : SelectedActor; break;
            case "voice-up": Audio.VoiceOverride = true; Settings.VoiceVolume = Mathf.Repeat(Settings.VoiceVolume + .25f, 1.25f); Save(); break;
            case "other-volume": Settings.OtherVoiceVolume = Mathf.Repeat(Settings.OtherVoiceVolume + .1f, .6f); Save(); break;
            case "audio-reset": Audio.PriorityActor = 0; Audio.VoiceOverride = false; Audio.RestoreVoices(); Audio.RestoreDevice(); Audio.Muted = false; Settings.MicrophoneName = ""; Settings.MicrophoneMode = MicMode.Normal; Save(); break;
            case "microphones": Audio.ReloadDevices(); section = "microphones"; break;
            case "microphone-next": microphoneIndex++; break;
            case "microphone-apply":
                if (Audio.Devices.Length > 0 && Audio.SelectDevice(microphoneIndex % Audio.Devices.Length))
                { Settings.MicrophoneName = Audio.DeviceName; Save(); Toast("Microphone requested: " + Audio.DeviceName); }
                break;
            case "bookmark": if (Selected?.UserId.Length > 0) { if (!Settings.Bookmarks.Add(Selected.UserId)) Settings.Bookmarks.Remove(Selected.UserId); Save(); } break;
            case "note": BeginEdit("note", Selected != null && Settings.Notes.TryGetValue(Selected.UserId, out string? note) ? note : ""); break;
            case "report": if (Selected != null && !Selected.Local) { reportUser = Selected.UserId; reportRoom = lastRoom; reportRoomObject = PhotonNetwork.CurrentRoom; section = "report"; } break;
            case "cheating": reportReason = 0; section = "confirm-report"; break;
            case "toxicity": reportReason = 1; section = "confirm-report"; break;
            case "hate": reportReason = 2; section = "confirm-report"; break;
            case "confirm-report": SubmitReport(); section = ""; reportUser = ""; break;
            case "cancel-report": section = ""; reportUser = ""; break;
            case "evidence": section = section == "evidence" ? "" : "evidence"; evidence = 0; break;
            case "evidence-next": evidence++; break;
            case "checker-options": section = section == "checker-options" ? "" : "checker-options"; break;
            case "database": section = "database"; listPage = 0; break;
            case "database-back": section = "checker-options"; listPage = 0; break;
            case "database-list": section = "database"; break;
            case "database-copy": GUIUtility.systemCopyBuffer = DatabaseText(); Toast("Copied database entry."); break;
            case "unmatched": section = "unmatched"; break;
            case "platforms": Page = PadPage.Checker; section = "platforms"; listPage = 0; break;
            case "cloud-account": section = "cloud-account"; break;
            case "cloud-signin": StartCoroutine(cloud.SignIn()); break;
            case "cloud-signout": cloud.SignOut(); cloudVersion = 0; break;
            case "cloud-save": CloudProfile(true); break;
            case "cloud-load": CloudProfile(false); break;
            case "cloud-code": GUIUtility.systemCopyBuffer = cloud.Code; break;
            case "join-zones": joinZoneStatus = JoinZoneStatus.Read(); log.LogInfo("Join-zone check: " + joinZoneStatus.Replace("\n", "; ")); break;
            case "checker-gun": section = ""; StartPlayerGun(true); break;
            case "history": section = section == "history" ? "" : "history"; break;
            case "copy-check": GUIUtility.systemCopyBuffer = CheckSummary(); Toast("Copied the evidence summary."); break;
            case "feed-refresh": if (!Feed.Busy) StartCoroutine(Feed.Refresh(Settings, () => { nextRefresh = 0; nextView = 0; })); break;
            case "room-edit": BeginEdit("room", roomCode); break;
            case "room-join": Join(roomCode); break;
            case "room-clipboard": Join(GUIUtility.systemCopyBuffer); break;
            case "room-copy": GUIUtility.systemCopyBuffer = lastRoom; Toast(lastRoom.Length == 0 ? "You are not in a room." : "Room code copied."); break;
            case "leave": if (NetworkSystem.Instance != null) { _ = NetworkSystem.Instance.ReturnToSinglePlayer(); Toast("Leaving room."); } break;
            case "public-hop": PublicHop(); break;
            case "private-hop": Join("CHUD" + UnityEngine.Random.Range(100000, 999999)); break;
            case "favorite-room": if (lastRoom.Length > 0) { if (Settings.FavoriteRooms.Contains(lastRoom)) Settings.FavoriteRooms.Remove(lastRoom); else Settings.FavoriteRooms.Add(lastRoom); Save(); } break;
            case "rooms": section = section == "rooms" ? "" : "rooms"; break;
            case "favorite-next": favoriteIndex++; break;
            case "favorite-join": if (Settings.FavoriteRooms.Count > 0) Join(Settings.FavoriteRooms[favoriteIndex % Settings.FavoriteRooms.Count]); break;
            case "media-prev": MediaControls.Transport(0xB1); break;
            case "media-play": MediaControls.Transport(0xB3); break;
            case "media-next": MediaControls.Transport(0xB0); break;
            case "sound-next": soundIndex++; break;
            case "sound-play": if (Media.Sounds.Length > 0 && !Media.Loading) StartCoroutine(Media.Play(soundIndex % Media.Sounds.Length, gameObject, Settings.SoundVolume)); break;
            case "sound-stop": Media.Stop(); break;
            case "sound-reload": Media.Reload(); Toast("Local sounds reloaded."); break;
            case "sound-volume": Settings.SoundVolume = Mathf.Repeat(Settings.SoundVolume + .15f, 1.05f); Save(); break;
            case "cast-link": Settings.CameraIntegration = !Settings.CameraIntegration; Save(); break;
            case "cast-more": castSection = (castSection + 1) % 4; break;
            case "cast-cloud": Application.OpenURL(AstraCompanions.CompanionCloud.Site + "/companions"); break;
            case "hand": Settings.Hand = Settings.Hand == PadHand.Left ? PadHand.Right : PadHand.Left; Settings.PinToWorld = false; GunLib.SetHand(Settings.Hand == PadHand.Right); Save(); break;
            case "pin": Settings.PinToWorld = !Settings.PinToWorld; Save(); break;
            case "input": section = "input"; break;
            case "input-wand": Settings.WandMode = !Settings.WandMode; Save(); break;
            case "input-vr": Settings.VrOpening = !Settings.VrOpening; Save(); break;
            case "input-talk": Settings.TalkInput = (TalkButton)(((int)Settings.TalkInput + 1) % 3); Save(); break;
            case "input-more": section = "input-more"; break;
            case "position": section = "position"; break;
            case "position-axis": positionAxis = (PalmAxis)(((int)positionAxis + 1) % 7); break;
            case "position-fine": finePosition = !finePosition; break;
            case "position-up": AdjustPosition(1); break;
            case "position-down": AdjustPosition(-1); break;
            case "position-center": world?.ApplyPlacement(true); break;
            case "position-reset": ResetPosition(); break;
            case "announce": Settings.AnnounceClients = !Settings.AnnounceClients; Save(); break;
            case "presence": Settings.SharePresence = !Settings.SharePresence; PublishPresence(); Save(); break;
            case "themes": section = "themes"; break;
            case "theme-next": int index = Array.FindIndex(PadTheme.Builtins, t => t.Name == Theme.Name); Theme = PadTheme.Builtins[(index + 1) % PadTheme.Builtins.Length]; Settings.Theme = Theme.Name; ApplyTheme(); Save(); break;
            case "theme-import": ImportTheme(GUIUtility.systemCopyBuffer); break;
            case "theme-export": GUIUtility.systemCopyBuffer = PadFiles.Serialize(Theme); Toast("Theme JSON copied."); break;
            case "theme-custom": if (custom != null) { Settings.Theme = "Custom"; ApplyTheme(); Save(); } break;
            case "cloud": section = "cloud"; break;
            case "cloud-checker": Navigate(PadPage.Settings); section = "cloud"; break;
            case "feed-url": BeginEdit("feed-url", Settings.DefinitionsUrl); break;
            case "feed-key": BeginEdit("feed-key", Settings.DefinitionsPublicKey); break;
            case "diagnostics": section = "diagnostics"; break;
            case "profiles": section = "profiles"; break;
            case "profile-name": BeginEdit("profile", profileName); break;
            case "profile-save": SaveProfile(); break;
            case "profile-load": LoadProfile(); break;
            case "request-reset": section = "reset"; break;
            case "settings-reset": Audio.Dispose(); Audio.Muted = false; Audio.PriorityActor = 0; Audio.VoiceOverride = false; Settings = new() { Notes = Settings.Notes, Bookmarks = Settings.Bookmarks, FavoriteRooms = Settings.FavoriteRooms }; PublishPresence(); GunLib.SetHand(false); ApplyTheme(); Save(); section = ""; Toast("Default settings restored; local notes and favorites kept."); break;
            case "back": section = ""; break;
            case "edit-ok": CommitEdit(); break;
            case "edit-cancel": Edit = ""; break;
            case "paste": Draft = PadSettings.Trim(GUIUtility.systemCopyBuffer, Edit == "feed-key" ? 4096 : 500); break;
            case "backspace": if (Draft.Length > 0) Draft = Draft.Substring(0, Draft.Length - 1); break;
            case "clear-input": Draft = ""; break;
            case "close": Visible = false; break;
        }
    }

    internal void Type(string value)
    {
        if (Edit.Length > 0 && Draft.Length < (Edit == "room" ? 10 : Edit == "feed-key" ? 4096 : 500)) Draft += value;
        RefreshView();
    }
    private void BeginEdit(string key, string value) { Edit = key; Draft = value; editingUser = key == "note" ? Selected?.UserId ?? "" : ""; }
    private void CommitEdit()
    {
        switch (Edit)
        {
            case "room": roomCode = RoomCode.Normalize(Draft); if (roomCode.Length == 0) Toast("Use 1-10 letters or numbers for a room code."); break;
            case "note": if (editingUser.Length > 0) Settings.Notes[editingUser] = PadSettings.Trim(Draft, 500); break;
            case "profile": profileName = new string(Draft.Where(char.IsLetterOrDigit).Take(24).ToArray()); if (profileName.Length == 0) profileName = "Default"; break;
            case "feed-url": Settings.DefinitionsUrl = PadSettings.Trim(Draft, 500); break;
            case "feed-key": Settings.DefinitionsPublicKey = PadSettings.Trim(Draft, 4096); break;
        }
        Edit = ""; Save();
    }

    private void Join(string input)
    {
        string code = RoomCode.Normalize(input);
        if (code.Length == 0) { Toast("Use a room code of 1-10 letters or numbers."); return; }
        if (PhotonNetworkController.Instance == null) { Toast("Room joining is not ready."); return; }
        PhotonNetworkController.Instance.AttemptToJoinSpecificRoom(code, JoinType.Solo);
        Toast("Requested room " + code + ". The game controls admission.");
    }
    private void PublicHop()
    {
        if (PhotonNetworkController.Instance == null || GorillaComputer.instance == null) { Toast("Room joining is not ready."); return; }
        var trigger = PhotonNetworkController.Instance.currentJoinTrigger ?? GorillaComputer.instance.GetJoinTriggerForZone("forest");
        PhotonNetworkController.Instance.AttemptToJoinPublicRoom(trigger); Toast("Requested a public room.");
    }
    private GorillaPlayerScoreboardLine? ScoreLine(PlayerCard card) => Object.FindObjectsByType<GorillaPlayerScoreboardLine>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.linePlayer?.UserId == card.UserId).OrderByDescending(l => l.gameObject.activeInHierarchy).FirstOrDefault();
    private void ToggleMute()
    {
        if (Selected == null || Selected.Local) return;
        var line = ScoreLine(Selected);
        if (line?.muteButton == null) { Toast("This player's native mute control is not ready."); return; }
        line.muteButton.isOn = !line.muteButton.isOn;
        line.PressButton(line.muteButton.isOn, GorillaPlayerLineButton.ButtonType.Mute);
        Toast("Native mute control requested for " + Selected.Name + ".");
    }
    private void SubmitReport()
    {
        var player = Players.Cards.FirstOrDefault(p => p.UserId == reportUser && !p.Local);
        if (player == null || !ReferenceEquals(reportRoomObject, PhotonNetwork.CurrentRoom) || reportRoom != lastRoom || PhotonNetwork.CurrentRoom?.Name != reportRoom || reportUser.Length == 0 || !PhotonNetwork.PlayerList.Any(p => p.UserId == reportUser)) { Toast("The player or room changed; no report was sent."); return; }
        var type = reportReason == 0 ? GorillaPlayerLineButton.ButtonType.Cheating : reportReason == 1 ? GorillaPlayerLineButton.ButtonType.Toxicity : GorillaPlayerLineButton.ButtonType.HateSpeech;
        GorillaPlayerScoreboardLine.ReportPlayer(player.UserId, type, player.Name);
        Toast("Native report requested for " + player.Name + ".");
    }
    private void PublishPresence()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null) return;
        PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { ["chudpad.version.v1"] = Settings.SharePresence ? Plugin.Build : null });
    }
    private void ImportTheme(string text)
    {
        var theme = PadFiles.Parse<PadTheme>(text);
        if (theme?.Valid() != true) { Toast("Invalid theme. All color values must be #RRGGBB."); return; }
        PadFiles.Write("theme.json", theme); custom = theme; Settings.Theme = "Custom"; ApplyTheme(); Save(); Toast("Custom theme applied.");
    }
    private void SaveProfile()
    {
        var profile = PadFiles.Parse<PadSettings>(PadFiles.Serialize(Settings))!;
        profile.Notes.Clear(); profile.Bookmarks.Clear(); profile.FavoriteRooms.Clear(); profile.SharePresence = false; profile.CameraIntegration = false;
        PadFiles.Write("Profiles/" + profileName + ".json", profile); Toast("Saved profile " + profileName + " without player notes or room codes.");
    }
    private void LoadProfile()
    {
        var profile = PadFiles.Read<PadSettings>("Profiles/" + profileName + ".json");
        if (profile == null) { Toast("That profile does not exist."); return; }
        profile.Normalize(); profile.Notes = Settings.Notes; profile.Bookmarks = Settings.Bookmarks; profile.FavoriteRooms = Settings.FavoriteRooms;
        profile.SharePresence = Settings.SharePresence; profile.CameraIntegration = Settings.CameraIntegration;
        Audio.Dispose(); Settings = profile; GunLib.SetHand(Settings.Hand == PadHand.Right); ApplyTheme(); Save(); Toast("Loaded profile " + profileName + ".");
        world?.ApplyPlacement(true);
    }
    private string CheckSummary()
    {
        var text = new StringBuilder("ChudPad marker observations - " + Feed.Current.Revision + "\nMarkers can be spoofed and do not prove cheating.\n");
        foreach (var player in Players.Cards.Take(64))
            text.AppendLine(player.Name + ": " + (player.Observations.Length == 0 ? "No known mods detected (unmarked mods may be present)" : string.Join(", ", ClientChecker.Names(player.Observations))));
        return text.ToString();
    }

    private void OnDestroy()
    {
        Input.Dispose();
        AstraCompanions.WandButtons.Remove("ChudPad");
        AstraCompanions.DesktopPanels.Remove("ChudPad");
        AstraCompanions.DesktopPointer.Remove("ChudPad");
        AstraCompanions.DesktopCursor.Tick(false);
        cloud.Dispose(); PadBridge.Press = null; PadBridge.SetDesktopCapture(false);
        StopAllCoroutines(); BindTyping(null); GunLib.Cleanup();
        if (Settings.SharePresence && PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null)
            PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { ["chudpad.version.v1"] = null });
        Feed.Dispose(); Audio.Dispose(); Media.Dispose(); world?.Dispose(); DisposeGui();
        if (logo != null) Destroy(logo);
        DisposeTabTextures();
        PointerMesh.Clear();
    }
}
