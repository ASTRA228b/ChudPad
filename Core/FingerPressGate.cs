// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public sealed class FingerPressGate
{
    private bool armed;
    private int contact;
    public void Reset() { armed = false; contact = 0; }
    public bool Tick(int target)
    {
        if (target == 0) { contact = 0; armed = true; return false; }
        if (!armed || contact == target) return false;
        contact = target; return true;
    }
}
