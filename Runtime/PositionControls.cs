// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Core;

namespace ChudPad.Runtime;

internal sealed partial class PadController
{
    private PalmAxis positionAxis;
    private bool finePosition;
    private static readonly string[] PositionNames = { "Side", "Height", "Distance", "Tilt", "Turn", "Roll", "Size" };
    private void PositionView(PadView view)
    {
        string name = PositionNames[(int)positionAxis];
        float value = Settings.CurrentPlacement().Value(positionAxis);
        string display = positionAxis == PalmAxis.Size ? (value * 100).ToString("0") + "%" : positionAxis >= PalmAxis.Pitch ? value.ToString("+0;-0;0") + " degrees" : (value * 100).ToString("+0.##;-0.##;0") + " cm";
        view.Text = Settings.Hand + " palm   |   Saved automatically\n" + name + ": " + display + "\nVR placement";
        view.Add(name + " -", "position-down"); view.Add(name + " +", "position-up");
        view.Add("Adjust: " + name, "position-axis"); view.Add("Fine Steps [" + (finePosition ? "ON" : "OFF") + "]", "position-fine");
        view.Add("Swap Hand", "hand"); view.Add("Recenter", "position-center"); view.Add("Reset This Hand", "position-reset"); view.Add("Back", "back");
    }
    private void AdjustPosition(int direction)
    {
        Settings.CurrentPlacement().Adjust(positionAxis, direction, finePosition);
        Save(); world?.ApplyPlacement();
    }
    private void ResetPosition()
    {
        if (Settings.Hand == PadHand.Left) Settings.LeftPlacement = new(); else Settings.RightPlacement = new();
        Save(); world?.ApplyPlacement(true);
    }
}
