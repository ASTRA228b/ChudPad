// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Companions;
using ChudPad.Core;
using Photon.Pun;
using UnityEngine;

namespace ChudPad.Runtime;

internal sealed partial class PadController
{
    internal void RefreshView()
    {
        var view = new PadView { Title = Page.ToString(), Footer = Notice, Key = Page + ":" + section + ":" + playerDetails + ":" + SelectedActor + ":" + listPage + ":" + evidence + ":" + castSection + ":" + Edit };
        if (Edit.Length > 0)
        {
            view.Title = "Edit " + Edit;
            view.Text = Draft;
            view.Add("Apply", "edit-ok"); view.Add("Cancel", "edit-cancel"); view.Add("Paste", "paste"); view.Add("Clear", "clear-input");
            View = view; world?.RefreshPanel(view); return;
        }
        switch (Page)
        {
            case PadPage.Home:
                view.Text = (Ready ? RoomLabel() : "Loading...") + "   |   " + Players.Cards.Count + " players\n" + Audio.MicrophoneStatus;
                view.Add(Audio.Muted ? "Unmute Mic" : "Mute Mic", "mute-self"); view.Add("Players", "players"); view.Add("Check Lobby", "checker");
                view.Add("Join Clipboard", "room-clipboard", Ready); view.Add("Camera Controls", "cast"); view.Add("Settings", "settings"); view.Add("Refresh", "refresh"); view.Add("Close", "close");
                break;
            case PadPage.Lobby: LobbyView(view); break;
            case PadPage.Players: PlayerView(view); break;
            case PadPage.Checker: CheckerView(view); break;
            case PadPage.Audio:
                if (section == "microphones")
                {
                    view.Text = "Using: " + PadSettings.Trim(Audio.DeviceName, 45) + "\nSelect: " + (Audio.Devices.Length == 0 ? "No microphones" : PadSettings.Trim(Audio.Devices[microphoneIndex % Audio.Devices.Length].Name, 45));
                    view.Add("Next Device", "microphone-next", Audio.Devices.Length > 0); view.Add("Use Selected Device", "microphone-apply", Audio.Devices.Length > 0); view.Add("Refresh Devices", "microphones"); view.Add("Back", "back"); break;
                }
                view.Text = Audio.MicrophoneStatus + "\n" + PadSettings.Trim(Audio.DeviceName, 45) + "\n" + Settings.MicrophoneMode + "   |   Input " + Mathf.RoundToInt(Audio.Level * 100) + "%\nVoice " + Mathf.RoundToInt(Settings.VoiceVolume * 100) + "%   Others " + Mathf.RoundToInt(Settings.OtherVoiceVolume * 100) +
                    "%\nPriority: " + (Players.Find(Audio.PriorityActor)?.Name ?? "None");
                view.Add(Audio.Muted ? "Unmute Mic" : "Mute Mic", "mute-self"); view.Add("Change Mic Mode", "mic-mode"); view.Add("Voice Volume +", "voice-up"); view.Add("Others Volume +", "other-volume");
                view.Add("Prioritize Selected", "priority", Selected != null && !Selected.Local); view.Add("Reset Audio", "audio-reset"); view.Add("Players", "players"); view.Add("Microphones", "microphones");
                break;
            case PadPage.Media:
                string sound = Media.Sounds.Length == 0 ? "Add WAV/OGG files to ChudPad/Sounds" : System.IO.Path.GetFileName(Media.Sounds[soundIndex % Media.Sounds.Length]);
                view.Text = "Sound: " + sound + "\nPlaying: " + Media.Track +
                    "\nVolume " + Mathf.RoundToInt(Settings.SoundVolume * 100) + "%   |   Local audio";
                view.Add("Previous Track", "media-prev"); view.Add("Play / Pause", "media-play"); view.Add("Next Track", "media-next"); view.Add("Next Sound", "sound-next", Media.Sounds.Length > 0);
                view.Add(Media.Loading ? "Loading..." : "Play Sound", "sound-play", Media.Sounds.Length > 0 && !Media.Loading); view.Add("Stop Sound", "sound-stop"); view.Add("Reload Sounds", "sound-reload"); view.Add("Sound Volume +", "sound-volume");
                break;
            case PadPage.Cast: CastView(view); break;
            case PadPage.Settings: SettingsView(view); break;
        }
        View = view; world?.RefreshPanel(view);
    }

    private string RoomLabel() => PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom?.Name ?? "Connected" : "Not connected";
    private void LobbyView(PadView view)
    {
        if (section == "rooms")
        {
            string favorite = Settings.FavoriteRooms.Count == 0 ? "None" : Settings.FavoriteRooms[favoriteIndex % Settings.FavoriteRooms.Count];
            view.Text = "Favorite: " + favorite + "\n\nFavorites\n" + string.Join("  ", Settings.FavoriteRooms.Take(10)) + "\n\nRecent rooms (this session)\n" + string.Join("  ", roomHistory.Reverse().Take(8));
            view.Add("Next Favorite", "favorite-next", Settings.FavoriteRooms.Count > 0); view.Add("Join Favorite", "favorite-join", Settings.FavoriteRooms.Count > 0); view.Add("Toggle Current Favorite", "favorite-room", PhotonNetwork.InRoom); view.Add("Back", "back"); return;
        }
        string mode = GorillaGameManager.instance?.GameModeName() ?? "Unavailable";
        view.Text = RoomLabel() + "   |   " + (PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom?.IsVisible == true ? "Public" : "Private" : "Offline") +
                    "\n" + mode + "   |   " + Players.Cards.Count + "/" + (PhotonNetwork.CurrentRoom?.MaxPlayers ?? 0) + " players\n" +
                    (PhotonNetwork.CloudRegion ?? "Region unavailable") + "   |   Local ping " + PhotonNetwork.GetPing() + " ms\nJoin code: " + (roomCode.Length == 0 ? "Not set" : roomCode);
        view.Add("Enter Room", "room-edit"); view.Add("Join Entered Room", "room-join", roomCode.Length > 0 && Ready); view.Add("Join Clipboard", "room-clipboard", Ready);
        view.Add("Public Hop", "public-hop", Ready); view.Add("New Private Room", "private-hop", Ready); view.Add("Disconnect", "leave", PhotonNetwork.InRoom);
        view.Add("Copy Room Code", "room-copy", PhotonNetwork.InRoom); view.Add("Favorites / History", "rooms");
    }

    private void PlayerView(PadView view)
    {
        PlayerCard? player = Selected;
        if (!playerDetails || player == null)
        {
            int pages = Math.Max(1, (Players.Cards.Count + 4) / 5); listPage = Math.Min(listPage, pages - 1);
            view.Text = Players.Cards.Count + " players   |   " + (listPage + 1) + "/" + pages;
            foreach (var card in Players.Cards.OrderByDescending(p => Settings.Bookmarks.Contains(p.UserId)).Skip(listPage * 5).Take(5)) view.Add((Settings.Bookmarks.Contains(card.UserId) ? "* " : "") + card.Name, "select:" + card.Actor);
            view.ListActions = view.Actions.Count;
            view.Add("Previous", "prev", listPage > 0); view.Add("Next", "next", listPage + 1 < pages); return;
        }
        if (section is "report" or "confirm-report")
        {
            view.Title = "Report " + player.Name;
            view.Text = section == "confirm-report" ? "Submit a native " + new[] { "cheating", "toxicity", "hate speech" }[reportReason] + " report for " + player.Name + "?\n\nChecker markers alone do not prove cheating.\nThis action is submitted only after you confirm." : "Choose a reason for the native report.\n\nPlayer: " + player.Name + "\nRoom: " + RoomLabel();
            if (section == "report") { view.Add("Cheating", "cheating"); view.Add("Toxicity", "toxicity"); view.Add("Hate Speech", "hate"); }
            else view.Add("Confirm Report", "confirm-report");
            view.Add("Cancel", "cancel-report"); return;
        }
        string note = Settings.Notes.TryGetValue(player.UserId, out string? value) ? PadSettings.Trim(value, 120) : "None";
        view.Title = player.Name;
        view.Text = player.Name + "   |   " + player.Platform + "\n" + player.PlatformSource + "   |   FPS: " + player.ReportedFps + "\n" + (player.Tagged ? "Tagged" : "Not tagged / unavailable") + "   |   Voice " + (player.Speaking ? "active" : "quiet") +
                    "\nMarkers: " + ClientChecker.Names(player.Observations).Length + (Settings.Bookmarks.Contains(player.UserId) ? "   |   Bookmarked" : "") + (note == "None" ? "" : "\nNote: " + note);
        view.Add("Native Mute / Unmute", "mute-player", !player.Local); view.Add(Audio.PriorityActor == player.Actor ? "Remove Priority" : "Prioritize Voice", "priority", !player.Local);
        view.Add("Toggle Bookmark", "bookmark", player.UserId.Length > 0); view.Add("Edit Local Note", "note", player.UserId.Length > 0); view.Add("Report...", "report", !player.Local && player.UserId.Length > 0);
        view.Add("Checker", "checker"); view.Add("Player List", "list");
    }

    private void CheckerView(PadView view)
    {
        if (section == "platforms")
        {
            int count = Math.Max(1, (Players.Cards.Count + 3) / 4); listPage = Math.Min(listPage, count - 1);
            view.Text = "Platforms   |   " + (listPage + 1) + "/" + count + "\n" + (Players.Cards.Count == 0 ? "Join a room" : string.Join("\n", Players.Cards.Skip(listPage * 4).Take(4).Select(p => p.Name + ": " + p.Platform + "\n" + p.PlatformSource)));
            view.Add("Previous", "prev", listPage > 0); view.Add("Next", "next", listPage + 1 < count); view.Add("Back", "database-back"); return;
        }
        if (section is "database" or "database-entry") { DatabaseView(view); return; }
        if (section == "unmatched")
        {
            var keys = Selected?.Unmatched ?? Array.Empty<string>();
            view.Text = (Selected?.Name ?? "No player") + "\nUnmatched keys (not mod detections)\n" + (keys.Length == 0 ? "None" : string.Join("\n", keys.Select(k => PadSettings.Trim(k.Replace("\n", " ").Replace("\r", " "), 60))));
            view.Add("Back", "evidence"); return;
        }
        if (section == "checker-options")
        {
            view.Text = Feed.Current.Rules.Count + " marker rules\n" + Feed.Status + "\nMatches are unverified, not proof of cheating.";
            view.Add("Session History", "history"); view.Add("Copy Lobby Summary", "copy-check");
            view.Add(Feed.Busy ? "Refreshing..." : "Refresh Definitions", "feed-refresh", !Feed.Busy); view.Add("Definition Settings", "cloud-checker");
            view.Add("Known Mods", "database");
            view.Add("Platforms", "platforms");
            view.Add("Back", "checker-options"); return;
        }
        if (section == "history")
        {
            view.Text = "Session observations (local)\n\n" + string.Join("\n", Players.History.Reverse().Take(8));
            view.Add("Back", "history"); view.Add("Copy Lobby Summary", "copy-check"); return;
        }
        var card = Selected;
        if (section == "evidence")
        {
            var observations = card?.Observations ?? Array.Empty<ClientObservation>();
            if (observations.Length == 0) view.Text = (card?.Name ?? "No player selected") + "\nNo known markers. Hidden mods may not appear.";
            else
            {
                var item = observations[evidence % observations.Length];
                view.Text = card!.Name + "  |  " + card.Platform + "\nDetected: " + string.Join(", ", ClientChecker.Names(observations)) + "\n\nEvidence " + (evidence % observations.Length + 1) + "/" + observations.Length + ": " + item.Client + "\n" + PadSettings.Trim(item.Property, 70) + " = " + PadSettings.Trim(item.Value, 80) + "\n" + PadSettings.Trim(item.Explanation, 190) + "\nSource: " + PadSettings.Trim(item.Source, 120);
            }
            view.Add("Next Evidence", "evidence-next", observations.Length > 1); view.Add("Back", "evidence"); view.Add("Copy Lobby Summary", "copy-check"); view.Add("Unmatched Keys", "unmatched", card != null); return;
        }
        var ordered = Players.Cards.OrderByDescending(p => p.Observations.Length > 0).ThenBy(p => p.Actor).ToArray();
        int pages = Math.Max(1, (ordered.Length + 2) / 3); listPage = Math.Min(listPage, pages - 1);
        var shown = ordered.Skip(listPage * 3).Take(3).ToArray();
        int matches = ordered.Count(p => p.Observations.Length > 0);
        view.Text = matches + " / " + ordered.Length + " matched   |   " + (listPage + 1) + "/" + pages + "\n" +
            (ordered.Length == 0 ? "Join a room to check its players." : string.Join("\n", shown.Select(p => PadSettings.Trim(p.Name, 20) + ": " +
                (p.Observations.Length == 0 ? "No known markers" : PadSettings.Trim(string.Join(", ", ClientChecker.Names(p.Observations)), 42))))) +
            "\nUnverified markers";
        foreach (var player in shown) view.Add(PadSettings.Trim(player.Name, 25) + "  [" + ClientChecker.Names(player.Observations).Length + " mods]", "check-player:" + player.Actor);
        view.ListActions = view.Actions.Count;
        view.Add("Previous", "prev", listPage > 0); view.Add("Next", "next", listPage + 1 < pages);
        view.Add("Rescan Lobby", "refresh"); view.Add("Checker Options", "checker-options");
    }

    private void CastView(PadView view)
    {
        var camera = Settings.CameraIntegration ? CastBridge.Status() : new CastStatus { Message = "The camera link is disabled." };
        bool ready = CastBridge.Available && Settings.CameraIntegration;
        if (!ready)
        {
            view.Text = !CastBridge.Available ? "ChudCast not connected" : "ChudCast ready   |   Link off";
            view.Add(Settings.CameraIntegration ? "Disable Camera Link" : "Enable Camera Link", "cast-link");
            view.ListActions = 1;
            return;
        }
        view.Text = (camera.Active ? "Live" : "Stopped") + "   |   " + camera.Mode + "\nTarget: " + (string.IsNullOrEmpty(camera.Target) ? "None" : camera.Target) +
                    "\nFOV " + camera.Fov.ToString("0") + "   Distance " + camera.Distance.ToString("0.0") + "\nHeight " + camera.Height.ToString("0.0") + "   Smooth " + camera.Smoothing.ToString("0.00");
        if (ready && camera.HasPreview) view.Preview = camera.Preview;
        view.Add(Settings.CameraIntegration ? "Disable Camera Link" : "Enable Camera Link", "cast-link");
        view.Add("More Controls", "cast-more");
        if (castSection == 0)
        {
            foreach (CameraAction action in new[] { CameraAction.FirstPerson, CameraAction.Chase, CameraAction.Front, CameraAction.Orbit, CameraAction.Free, CameraAction.Handheld }) view.Add(action == CameraAction.FirstPerson ? "First Person" : action == CameraAction.Free ? "Free Camera" : action.ToString(), "camera:" + action, ready);
        }
        else if (castSection == 1)
        {
            view.Add("FOV +", "camera:SetFov:" + Math.Min(120, camera.Fov + 5).ToString(System.Globalization.CultureInfo.InvariantCulture), ready);
            view.Add("Distance +", "camera:SetDistance:" + Math.Min(10, camera.Distance + .25f).ToString(System.Globalization.CultureInfo.InvariantCulture), ready);
            view.Add("Height +", "camera:SetHeight:" + Math.Min(5, camera.Height + .1f).ToString(System.Globalization.CultureInfo.InvariantCulture), ready);
            view.Add("Smoothing +", "camera:SetSmoothing:" + Math.Min(1, camera.Smoothing + .1f).ToString(System.Globalization.CultureInfo.InvariantCulture), ready);
            view.Add("Stationary", "camera:Stationary", ready); view.Add("Overhead", "camera:Overhead", ready);
        }
        else if (castSection == 2)
        {
            view.Add("Previous Player", "camera:PreviousPlayer", ready); view.Add("Next Player", "camera:NextPlayer", ready); view.Add("Take Shot", "camera:Take", ready);
            view.Add("Save Shot", "camera:SaveShot", ready); view.Add("Reset Camera", "camera:Reset", ready); view.Add("Stop Camera", "camera:Stop", ready);
        }
        else { view.Add("Menu View", "camera:Menus", ready); view.Add("Casting Website", "cast-cloud"); }
    }

    private void SettingsView(PadView view)
    {
        if (section == "position") { PositionView(view); return; }
        if (section == "input")
        {
            bool wand = AstraCompanions.WandButtons.Enabled;
            view.Text = "Open: O / " + (Settings.VrOpening ? ControllerBindings.OpenName(Settings.Hand, wand) : "VR disabled") +
                (wand ? "\nWand: left ChudOS / right ChudPad" : "") +
                (wand && !Settings.WandMode ? "\nEnabled by ChudOS" : "") +
                (Settings.TalkInput == TalkButton.Auto ? "\nAuto talk: " + (wand ? "opposite grip" : "opposite primary") : "") + "\nV always works for push-to-talk.";
            view.Add("HTC Wand Mode [" + (Settings.WandMode ? "ON" : "OFF") + "]", "input-wand");
            view.Add("VR Opening [" + (Settings.VrOpening ? "ON" : "OFF") + "]", "input-vr");
            view.Add("Talk Input: " + Settings.TalkInput, "input-talk"); view.Add("Back", "back"); return;
        }
        if (section == "input-more")
        {
            view.Text = "More settings";
            view.Add("Marker Notices", "announce"); view.Add("Presence On / Off", "presence");
            view.Add("Diagnostics", "diagnostics"); view.Add("Back", "back"); return;
        }
        if (section == "cloud-account")
        {
            view.Text = cloud.Status + (cloud.Code.Length == 0 ? "" : "\nCode: " + cloud.Code);
            view.Add("Sign In", "cloud-signin", !cloud.Busy && !cloud.SigningIn); view.Add("Sign Out", "cloud-signout");
            view.Add("Load Cloud Profile", "cloud-load", cloud.SignedIn && !cloud.Busy); view.Add("Save Cloud Profile", "cloud-save", cloud.SignedIn && !cloud.Busy);
            view.Add("Copy Code", "cloud-code", cloud.Code.Length > 0); view.Add("Back", "cloud"); return;
        }
        if (section == "themes")
        {
            view.Text = Theme.Name + (custom != null ? "\nCustom theme saved" : "");
            view.Add("Next Theme", "theme-next"); view.Add("Import Theme JSON", "theme-import"); view.Add("Copy Theme JSON", "theme-export"); view.Add("Saved Custom Theme", "theme-custom", custom != null); view.Add("Back", "back"); return;
        }
        if (section == "cloud")
        {
            view.Text = "Definition feed\n" + Feed.Status + "\nRevision: " + Feed.Current.Revision + "\nRules: " + Feed.Current.Rules.Count + "\nFeed: " + (Settings.DefinitionsUrl.Length == 0 ? "Not configured" : PadSettings.Trim(Settings.DefinitionsUrl, 120)) +
                        "\nPublic key: " + (Settings.DefinitionsPublicKey.Length == 0 ? "Not set" : "Saved") + "\nNo player data uploaded.";
            view.Add("HTTPS Feed URL", "feed-url"); view.Add("Pinned Public Key", "feed-key"); view.Add("Refresh Signed Feed", "feed-refresh", !Feed.Busy); view.Add("Cloud Account", "cloud-account"); view.Add("Back", "back"); return;
        }
        if (section == "profiles")
        {
            view.Text = "Profile: " + profileName + "\nSettings + theme only. Personal data stays separate.";
            view.Add("Profile Name", "profile-name"); view.Add("Save Profile", "profile-save"); view.Add("Load Profile", "profile-load"); view.Add("Back", "back"); return;
        }
        if (section == "diagnostics")
        {
            view.Text = "ChudPad " + Plugin.Build + "\nGame ready: " + Ready + "\nData: " + PadFiles.Root + "\nCamera protocol: " + CastBridge.Protocol +
                        "\nCamera provider: " + CastBridge.Available + "\nDefinition rules: " + Feed.Current.Rules.Count + "\n\nRecent notices\n" + string.Join("\n", notices.Reverse().Take(4));
            if (joinZoneStatus.Length > 0) view.Text += "\n\n" + joinZoneStatus;
            view.Add("Check Join Zones", "join-zones"); view.Add("Refresh", "refresh"); view.Add("Reset Settings...", "request-reset"); view.Add("Back", "back"); return;
        }
        if (section == "reset")
        {
            view.Text = "Restore default functional settings and the Midnight theme?\nLocal player notes, bookmarks and room favorites will be kept.\nCamera integration, presence and marker notices will turn off.";
            view.Add("Reset Settings", "settings-reset"); view.Add("Cancel", "back"); return;
        }
        view.Text = Settings.Hand + " hand   |   " + (Settings.PinToWorld ? "Pinned in world" : "Follows hand") + "\nMarker alerts " + (Settings.AnnounceClients ? "on" : "off") + "   |   Presence " + (Settings.SharePresence ? "on" : "off") +
                    "\nOpen: O / " + (Settings.VrOpening ? ControllerBindings.OpenName(Settings.Hand, AstraCompanions.WandButtons.Enabled) : "VR disabled");
        view.Add("Themes", "themes"); view.Add("Position", "position"); view.Add(Settings.PinToWorld ? "Unpin" : "Pin To World", "pin"); view.Add("Input", "input");
        view.Add("Profiles", "profiles"); view.Add("Cloud Feed", "cloud"); view.Add("More", "input-more");
    }
}
