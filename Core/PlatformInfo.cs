// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public sealed class PlatformInfo
{
    public string Name = "Unknown", Source = "Unavailable";
    public static PlatformInfo Read(string? native, string? advertised)
    {
        string game = Clean(native), property = Clean(advertised);
        if (Known(game)) return new() { Name = game, Source = "Game-reported" };
        if (Known(property)) return new() { Name = property, Source = "Advertised, unverified" };
        return new();
    }
    private static string Clean(string? text) => PadSettings.Trim(new string((text ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim(), 40);
    private static bool Known(string text) => text.Length > 0 && !new[] { "unknown", "unavailable", "none", "null", "false", "0" }.Contains(text, StringComparer.OrdinalIgnoreCase);
}
