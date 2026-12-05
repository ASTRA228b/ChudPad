// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public static class PalmPlacement
{
    public const float Scale = .00065f, Gap = .025f;
    public static float CenterX(PadHand hand, float size = 1) => -(PortraitLayout.Width / 2f + 2) * Scale * size - Gap;
    public static float OffsetX(PadHand hand, float size, float side) => CenterX(hand, size) - side;
    public static bool ShowContact(float depth, float scale, bool inside) => inside && scale > 0 && !float.IsInfinity(scale) && Math.Abs(depth) <= .03f * scale;
}
