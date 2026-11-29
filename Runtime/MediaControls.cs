// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using ChudPad.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ChudPad.Runtime;

internal sealed class MediaControls : IDisposable
{
    private AudioSource? source;
    private UnityWebRequest? request;
    private AudioClip? clip;
    internal bool Loading;
    internal string Track = "No local sound selected";
    internal string[] Sounds = Array.Empty<string>();
    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    internal static void Transport(byte key)
    {
        keybd_event(key, 0, 0, UIntPtr.Zero);
        keybd_event(key, 0, 2, UIntPtr.Zero);
    }
    internal void Reload()
    {
        string folder = Path.Combine(PadFiles.Root, "Sounds"); Directory.CreateDirectory(folder);
        Sounds = Directory.EnumerateFiles(folder).Where(p => new[] { ".wav", ".ogg" }.Contains(Path.GetExtension(p).ToLowerInvariant())).OrderBy(Path.GetFileName).Take(64).ToArray();
    }
    internal IEnumerator Play(int index, GameObject owner, float volume)
    {
        if (Loading || index < 0 || index >= Sounds.Length) yield break;
        string file = Sounds[index];
        if (!File.Exists(file) || new FileInfo(file).Length > 25 * 1024 * 1024) { Track = "Sound missing or exceeds 25 MB."; yield break; }
        Loading = true;
        using UnityWebRequest active = UnityWebRequestMultimedia.GetAudioClip(new Uri(file).AbsoluteUri, Path.GetExtension(file).Equals(".ogg", StringComparison.OrdinalIgnoreCase) ? AudioType.OGGVORBIS : AudioType.WAV);
        request = active; active.timeout = 15;
        try
        {
            yield return active.SendWebRequest();
            if (active.result != UnityWebRequest.Result.Success) { Track = "Sound could not be loaded."; yield break; }
            Stop();
            clip = DownloadHandlerAudioClip.GetContent(active);
            source ??= owner.AddComponent<AudioSource>();
            source.spatialBlend = 0; source.playOnAwake = false; source.clip = clip; source.volume = volume; source.Play();
            Track = Path.GetFileNameWithoutExtension(file);
        }
        finally { Loading = false; request = null; }
    }
    internal void Stop()
    {
        if (source != null) { source.Stop(); source.clip = null; }
        if (clip != null) UnityEngine.Object.Destroy(clip);
        clip = null;
    }
    public void Dispose() { request?.Abort(); request?.Dispose(); request = null; Stop(); if (source != null) UnityEngine.Object.Destroy(source); }
}
