// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public sealed class PadTheme
{
    public string Name = "Custom";
    public string Background = "#10131D", Panel = "#1A2030", Accent = "#82D9F7", Pressed = "#397F9E";
    public string Text = "#F3F7FC", Muted = "#A5B3C8", Good = "#75D7AE", Warning = "#F0BF73";
    public string GradientEnd = "#242D46";

    public static readonly PadTheme[] Builtins =
    {
        new() { Name = "Midnight" },
        new() { Name = "Astra", Background = "#15101E", Panel = "#241B32", Accent = "#CA9DFB", Pressed = "#754E9C", GradientEnd = "#342345" },
        new() { Name = "Mint", Background = "#0C1816", Panel = "#142A25", Accent = "#7BE4C2", Pressed = "#2D7965", GradientEnd = "#23443D" },
        new() { Name = "Rose", Background = "#1C131A", Panel = "#30212B", Accent = "#F5A8CC", Pressed = "#9B5278", GradientEnd = "#48263B" },
        new() { Name = "Amber", Background = "#1C1811", Panel = "#2D271B", Accent = "#F0CA7E", Pressed = "#937137", GradientEnd = "#403421" },
        new() { Name = "High Contrast", Background = "#080808", Panel = "#191919", Accent = "#FFFFFF", Pressed = "#626262", Muted = "#DDDDDD", GradientEnd = "#191919" }
    };

    public bool Valid() => !string.IsNullOrWhiteSpace(Name) && Name.Length <= 48 &&
        new[] { Background, Panel, Accent, Pressed, Text, Muted, Good, Warning, GradientEnd }.All(ValidColor);
    public static bool ValidColor(string? value) => value != null && value.Length == 7 && value[0] == '#' && value.Skip(1).All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F');
}
