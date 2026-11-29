// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Core;
using Photon.Voice.Unity;
using Photon.Voice;
using UnityEngine;

namespace ChudPad.Runtime;

internal sealed class AudioControls
{
    internal bool Muted;
    internal int PriorityActor;
    internal bool VoiceOverride;
    private Recorder? recorder;
    private bool micOwned, originalTransmit, appliedTransmit;
    private readonly Dictionary<AudioSource, (float Original, float Applied)> voices = new();
    private float nextVoices;
    private bool deviceOwned;
    private DeviceInfo originalDevice, appliedDevice;
    internal DeviceInfo[] Devices = Array.Empty<DeviceInfo>();
    internal string DeviceName => recorder?.MicrophoneDevice.Name ?? "Game default";
    internal string MicrophoneStatus => recorder == null ? "Microphone not ready" : (recorder.TransmitEnabled ? "Transmitting enabled" : "Transmission muted");
    internal float Level
    {
        get
        {
            try { return recorder?.LevelMeter == null ? 0 : PadSettings.Clamp(recorder.LevelMeter.CurrentPeakAmp, 0, 1); }
            catch { return 0; }
        }
    }
    internal void Tick(PadSettings settings, bool ptt, IReadOnlyList<PlayerCard> players)
    {
        var activeRecorder = GorillaTagger.Instance?.myRecorder;
        if (activeRecorder != recorder)
        {
            RestoreMic(); RestoreDevice(); recorder = activeRecorder;
            if (recorder != null && settings.MicrophoneName.Length > 0)
            {
                try
                {
                    ReloadDevices();
                    int selected = Array.FindIndex(Devices, d => d.Name == settings.MicrophoneName);
                    if (selected >= 0) SelectDevice(selected);
                }
                catch { Devices = Array.Empty<DeviceInfo>(); }
            }
        }
        bool overrideMic = Muted || settings.MicrophoneMode != MicMode.Normal;
        if (overrideMic && recorder != null)
        {
            if (!micOwned) { originalTransmit = recorder.TransmitEnabled; micOwned = true; }
            appliedTransmit = !Muted && (settings.MicrophoneMode == MicMode.PushToTalk ? ptt : settings.MicrophoneMode != MicMode.PushToMute || !ptt);
            recorder.TransmitEnabled = appliedTransmit;
        }
        else RestoreMic();
        if (!VoiceOverride && PriorityActor == 0) { RestoreVoices(); return; }
        if (Time.unscaledTime < nextVoices) return;
        nextVoices = Time.unscaledTime + .2f;
        foreach (PlayerCard card in players)
        {
            if (card.Local || card.Rig == null) continue;
            AudioSource? audio = card.Voice;
            if (audio == null) continue;
            float volume = PriorityActor == 0 || PriorityActor == card.Actor ? settings.VoiceVolume : settings.OtherVoiceVolume;
            if (!voices.TryGetValue(audio, out var state)) state = (audio.volume, audio.volume);
            voices[audio] = (state.Original, volume);
            // Native mute is never overridden by prioritization.
            audio.volume = volume;
        }
    }
    private void RestoreMic()
    {
        if (micOwned && recorder != null && recorder.TransmitEnabled == appliedTransmit) recorder.TransmitEnabled = originalTransmit;
        micOwned = false;
    }
    internal void RestoreVoices()
    {
        foreach (var pair in voices)
            if (pair.Key != null && Mathf.Approximately(pair.Key.volume, pair.Value.Applied)) pair.Key.volume = pair.Value.Original;
        voices.Clear();
    }
    internal void ReloadDevices()
    {
        var source = recorder?.MicrophonesEnumerator;
        if (source?.IsSupported != true) { Devices = Array.Empty<DeviceInfo>(); return; }
        source.Refresh(); Devices = source is IEnumerable<DeviceInfo> devices ? devices.Take(32).ToArray() : Array.Empty<DeviceInfo>();
    }
    internal bool SelectDevice(int index)
    {
        if (recorder == null || index < 0 || index >= Devices.Length) return false;
        if (!deviceOwned) { originalDevice = recorder.MicrophoneDevice; deviceOwned = true; }
        appliedDevice = Devices[index]; recorder.MicrophoneDevice = appliedDevice; recorder.RestartRecording(true); return true;
    }
    internal void RestoreDevice()
    {
        try
        {
            if (deviceOwned && recorder != null && recorder.MicrophoneDevice == appliedDevice)
            { recorder.MicrophoneDevice = originalDevice; recorder.RestartRecording(true); }
        }
        catch { }
        deviceOwned = false;
    }
    internal void Dispose() { RestoreMic(); RestoreDevice(); RestoreVoices(); recorder = null; }
}
