// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public sealed class SelectionGate
{
    private bool armed;
    public void Reset() => armed = false;
    public bool Tick(bool held, bool blocked)
    {
        if (!held) { armed = true; return false; }
        if (!armed) return false;
        armed = false; return !blocked;
    }
}
