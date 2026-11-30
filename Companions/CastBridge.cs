// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using UnityEngine;
using Newtonsoft.Json;
using ChudPad.Core;

namespace ChudPad.Companions;

public enum CameraAction { Activate, Stop, FirstPerson, Chase, Front, Orbit, Free, Handheld, Stationary, Overhead, PreviousPlayer, NextPlayer, LockTarget, Reset, Take, SaveShot, RecallShot, SetFov, SetDistance, SetHeight, SetSmoothing, AutoDirector, Overlay, Menus }

public sealed class CastStatus
{
    public bool Active, HasPreview;
    public string Mode = "", Target = "", Message = "";
    public float Fov = 70, Distance = 2, Height = .3f, Smoothing = .5f;
    [JsonIgnore] public Texture? Preview;
}

public interface ICastProvider
{
    int Protocol { get; }
    string Version { get; }
    CastStatus ReadStatus();
    bool TryCommand(CameraAction action, float value, string targetId, out string message);
}

public static class CastBridge
{
    public const int Protocol = 1;
    private static ICastProvider? provider;
    public static bool Available => provider != null;
    public static bool Register(ICastProvider value)
    {
        if (value == null || provider != null) return false;
        try { if (value.Protocol != Protocol) return false; provider = value; return true; }
        catch { return false; }
    }
    public static object? Register(int protocol, string version, Func<string, string> exchange, Func<Texture?> preview)
    {
        if (protocol != Protocol || exchange == null || preview == null || version == null || version.Length > 64) return null;
        var link = new DelegateProvider(version, exchange, preview);
        return Register(link) ? link : null;
    }
    public static void Unregister(object token) { if (ReferenceEquals(provider, token)) provider = null; }
    public static void Unregister(ICastProvider value) { if (ReferenceEquals(provider, value)) provider = null; }
    public static CastStatus Status()
    {
        try
        {
            if (!Available) return new() { Message = "ChudCast is not installed or connected. Camera controls are unavailable." };
            var status = provider!.ReadStatus();
            if (status == null) throw new InvalidOperationException();
            status.Mode = PadSettings.Trim(status.Mode, 64); status.Target = PadSettings.Trim(status.Target, 64); status.Message = PadSettings.Trim(status.Message, 240);
            status.Fov = PadSettings.Clamp(status.Fov, 20, 140); status.Distance = PadSettings.Clamp(status.Distance, 0, 30); status.Height = PadSettings.Clamp(status.Height, -5, 10); status.Smoothing = PadSettings.Clamp(status.Smoothing, 0, 1);
            return status;
        }
        catch { provider = null; return new() { Message = "The camera provider disconnected." }; }
    }
    public static bool Send(CameraAction action, float value, string target, out string message)
    {
        if (!Available) { message = "A compatible ChudCast camera provider is required."; return false; }
        if (!Enum.IsDefined(typeof(CameraAction), action) || float.IsNaN(value) || float.IsInfinity(value) || target == null || target.Length > 128) { message = "Invalid camera command."; return false; }
        try { return provider!.TryCommand(action, value, target, out message); }
        catch { provider = null; message = "The camera provider disconnected."; return false; }
    }

    private sealed class DelegateProvider : ICastProvider
    {
        public int Protocol => CastBridge.Protocol;
        public string Version { get; }
        private readonly Func<string, string> exchange;
        private readonly Func<Texture?> preview;
        internal DelegateProvider(string version, Func<string, string> call, Func<Texture?> image) { Version = version; exchange = call; preview = image; }
        public CastStatus ReadStatus()
        {
            var status = PadFiles.Parse<CastStatus>(exchange("{\"Action\":\"Status\"}"), 16384) ?? throw new InvalidOperationException();
            status.Preview = preview(); status.HasPreview = status.Preview != null; return status;
        }
        public bool TryCommand(CameraAction action, float value, string targetId, out string message)
        {
            var reply = PadFiles.Parse<Reply>(exchange(JsonConvert.SerializeObject(new { Action = action.ToString(), Value = value, TargetId = targetId })), 4096);
            message = PadSettings.Trim(reply?.Message, 240);
            return reply?.Success == true;
        }
        private sealed class Reply { public bool Success { get; set; } public string Message { get; set; } = ""; }
    }
}
