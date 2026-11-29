// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public readonly struct PadBox
{
    public readonly float X, Y, Width, Height;
    public PadBox(float x, float y, float width, float height) { X = x; Y = y; Width = width; Height = height; }
}

public static class PortraitLayout
{
    public const int Width = 480, Height = 760, MinHeight = 520, TabOutset = 108;
    public static readonly PadBox Sidebar = new(-108, 62, 96, 442);
    public static PadBox Nav(int index)
    {
        if (index is < 0 or >= 8) throw new ArgumentOutOfRangeException(nameof(index));
        return new(-100, 70 + index * 54, 80, 48);
    }
    public static PadBox Action(int index)
    {
        if (index is < 0 or >= 8) throw new ArgumentOutOfRangeException(nameof(index));
        return new(18, ActionTop(Content.Height, true) + index * 38, 444, 32);
    }
    public static float ActionTop(float contentHeight, bool scrolling) => Content.Y + contentHeight + (scrolling ? 30 : 14);
    public static float PanelHeight(int actions, float contentHeight, bool scrolling) => Math.Max(MinHeight, Math.Min(Height, ActionTop(contentHeight, scrolling) + Math.Max(0, Math.Min(8, actions)) * 38 + 54));
    public static int Rows(int actions, int listActions) { actions = Math.Max(0, Math.Min(8, actions)); listActions = Math.Max(0, Math.Min(actions, listActions)); return listActions + (actions - listActions + 1) / 2; }
    public static PadBox CompactAction(int index, int listActions, float contentHeight, bool scrolling)
    {
        if (index is < 0 or >= 8) throw new ArgumentOutOfRangeException(nameof(index));
        listActions = Math.Max(0, Math.Min(8, listActions));
        bool list = index < listActions; int cell = Math.Max(0, index - listActions);
        return new(18 + (list ? 0 : cell % 2 * 226), ActionTop(contentHeight, scrolling) + (list ? index : listActions + cell / 2) * 38, list ? 444 : 218, 32);
    }
    public static readonly PadBox Content = new(18, 78, 444, 228);
    public static readonly PadBox Footer = new(18, Height - 42, 444, 30);
}
