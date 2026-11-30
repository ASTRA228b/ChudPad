// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using UnityEngine;

namespace ChudPad.Companions;

public static class PadBridge
{
    internal static Func<Ray, bool>? Press;
    public static bool DesktopCaptured { get; private set; }
    public static void SetDesktopCapture(bool value) => DesktopCaptured = value;
    public static bool DesktopPress(Ray ray) => Press?.Invoke(ray) == true;
}
