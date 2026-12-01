// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public static class DesktopPlacement
{
    public const float X = -.12f, Y = -.02f, Distance = .8f;
    public static float CenterX(float halfHeight, float aspect, float scale) => halfHeight * aspect * .475f + PortraitLayout.TabOutset * scale / 2;
    public static float Scale(float halfHeight, float aspect, float panelHeight, bool beside = false)
    {
        if (float.IsNaN(halfHeight) || float.IsInfinity(halfHeight) || halfHeight <= 0 || float.IsNaN(aspect) || float.IsInfinity(aspect) || aspect <= 0 || float.IsNaN(panelHeight) || float.IsInfinity(panelHeight) || panelHeight <= 0) return .0005f;
        double horizontal = Math.Max(.01, beside ? halfHeight * aspect * .425 : halfHeight * aspect * .9 - Math.Abs(X)) / (PortraitLayout.Width / 2.0 + PortraitLayout.TabOutset / (beside ? 2.0 : 1.0));
        double vertical = Math.Max(.01, halfHeight * .9 - Math.Abs(Y)) / (panelHeight / 2.0);
        return (float)Math.Min(horizontal, vertical);
    }
}
