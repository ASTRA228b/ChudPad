// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public enum PadPage { Home, Lobby, Players, Checker, Audio, Media, Cast, Settings }
public enum PadHand { Left, Right }
public enum MicMode { Normal, PushToTalk, PushToMute }
public enum TalkButton { Auto, OppositeGrip, KeyboardOnly }

public sealed class PadSettings
{
    public int Schema = 1;
    public PadPage LastPage;
    public PadHand Hand;
    public bool PinToWorld, AnnounceClients, SharePresence, CameraIntegration;
    public bool WandMode;
    public bool VrOpening = true;
    public TalkButton TalkInput;
    public MicMode MicrophoneMode;
    public float VoiceVolume = 1f, OtherVoiceVolume = .3f, SoundVolume = .35f;
    public string Theme = "Midnight";
    public string MicrophoneName = "";
    public string DefinitionsUrl = "", DefinitionsPublicKey = "";
    public PalmSettings LeftPlacement = new(), RightPlacement = new();
    public PalmSettings CurrentPlacement() => Hand == PadHand.Left ? LeftPlacement : RightPlacement;
    public List<string> FavoriteRooms = new();
    public Dictionary<string, string> Notes = new();
    public HashSet<string> Bookmarks = new();

    public void Normalize()
    {
        Schema = 1;
        if (!Enum.IsDefined(typeof(TalkButton), TalkInput)) TalkInput = TalkButton.Auto;
        LeftPlacement ??= new(); RightPlacement ??= new(); LeftPlacement.Normalize(); RightPlacement.Normalize();
        if (!Enum.IsDefined(typeof(PadPage), LastPage)) LastPage = PadPage.Home;
        if (!Enum.IsDefined(typeof(PadHand), Hand)) Hand = PadHand.Left;
        if (!Enum.IsDefined(typeof(MicMode), MicrophoneMode)) MicrophoneMode = MicMode.Normal;
        VoiceVolume = Clamp(VoiceVolume, 0, 1);
        OtherVoiceVolume = Clamp(OtherVoiceVolume, 0, 1);
        SoundVolume = Clamp(SoundVolume, 0, 1);
        Theme = Trim(Theme, 48);
        MicrophoneName = Trim(MicrophoneName, 200);
        DefinitionsUrl = Trim(DefinitionsUrl, 500);
        DefinitionsPublicKey = Trim(DefinitionsPublicKey, 4096);
        FavoriteRooms = (FavoriteRooms ?? new()).Select(RoomCode.Normalize).Where(x => x.Length > 0).Distinct().Take(30).ToList();
        Notes = (Notes ?? new()).Where(x => x.Key.Length is > 0 and <= 128).Take(200).ToDictionary(x => x.Key, x => Trim(x.Value, 500));
        Bookmarks = new((Bookmarks ?? new()).Where(x => x.Length is > 0 and <= 128).Take(200));
    }

    public static float Clamp(float value, float min, float max) => float.IsNaN(value) || float.IsInfinity(value) ? min : Math.Max(min, Math.Min(max, value));
    public static string Trim(string? value, int max) => value == null ? "" : value.Substring(0, Math.Min(value.Length, max)).Trim();
}

public static class RoomCode
{
    public static string Normalize(string? input)
    {
        string code = (input ?? "").Trim().ToUpperInvariant();
        return code.Length is > 0 and <= 10 && code.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9') ? code : "";
    }
}
