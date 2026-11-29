// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using UnityEngine;

namespace ChudPad.Runtime;

internal sealed class PadAction
{
    internal string Label, Command;
    internal bool Enabled;
    internal PadAction(string label, string command, bool enabled = true) { Label = label; Command = command; Enabled = enabled; }
}

internal sealed class PadView
{
    internal string Title = "", Text = "", Footer = "", Key = "";
    internal readonly List<PadAction> Actions = new();
    internal Texture? Preview;
    internal int ListActions;
    internal void Add(string label, string command, bool enabled = true)
    {
        if (Actions.Count < 8) Actions.Add(new(label, command, enabled));
    }
}
