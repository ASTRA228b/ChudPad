// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public static class PalmPlacement
{
    public const float Scale = .00065f, Gap = .025f;
    public static float CenterX(PadHand hand, float size = 1) => hand == PadHand.Left
        ? -(PortraitLayout.Width / 2f + 2) * Scale * size - Gap
        : (PortraitLayout.Width / 2f + PortraitLayout.TabOutset + 2) * Scale * size + Gap;
}
