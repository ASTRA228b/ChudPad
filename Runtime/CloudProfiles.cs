// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using AstraCompanions;
using Newtonsoft.Json.Linq;

namespace ChudPad.Runtime;

internal sealed partial class PadController
{
    private readonly CompanionCloud cloud = new();
    private long cloudVersion;
    private void CloudProfile(bool save)
    {
        if (!cloud.SignedIn || cloud.Busy) return;
        if (save) StartCoroutine(cloud.Call(new { Action = "ProfileSave", Product = "chudpad", Name = "Default", Version = cloudVersion,
            Settings = new { Settings.Theme, Hand = (int)Settings.Hand, Settings.PinToWorld, Settings.VoiceVolume, Settings.OtherVoiceVolume, Settings.SoundVolume } }, result => { cloudVersion = (long?)result["Version"] ?? 0; cloud.Status = "Profile saved"; RefreshView(); }));
        else StartCoroutine(cloud.Call(new { Action = "ProfileGet", Product = "chudpad", Name = "Default" }, result =>
        {
            cloudVersion = (long?)result["Version"] ?? 0;
            if (result["Settings"] is not JObject saved) { cloud.Status = "No saved profile"; return; }
            Settings.Theme = (string?)saved["Theme"] ?? Settings.Theme;
            Settings.Hand = (Core.PadHand)((int?)saved["Hand"] ?? (int)Settings.Hand);
            Settings.PinToWorld = (bool?)saved["PinToWorld"] ?? Settings.PinToWorld;
            Settings.VoiceVolume = (float?)saved["VoiceVolume"] ?? Settings.VoiceVolume;
            Settings.OtherVoiceVolume = (float?)saved["OtherVoiceVolume"] ?? Settings.OtherVoiceVolume;
            Settings.SoundVolume = (float?)saved["SoundVolume"] ?? Settings.SoundVolume;
            Settings.Normalize(); Libraries.GunLib.SetHand(Settings.Hand == Core.PadHand.Right); Save(); ApplyTheme(); cloud.Status = "Profile loaded"; RefreshView();
        }));
    }
}
