// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Core;
using UnityEngine;

namespace ChudPad.Runtime;

internal static class TabArtwork
{
    internal static Texture2D Create(PadPage page)
    {
        const int size = 64;
        var pixels = new Color[size * size];
        void Line(float x1, float y1, float x2, float y2)
        {
            var a = new Vector2(x1 * 2, y1 * 2); var b = new Vector2(x2 * 2, y2 * 2); Vector2 ab = b - a;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - 3)), maxX = Mathf.Min(63, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + 3));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - 3)), maxY = Mathf.Min(63, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + 3));
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                var p = new Vector2(x + .5f, y + .5f); float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
                float alpha = Mathf.Clamp01(2 - Vector2.Distance(p, a + ab * t)); int index = y * size + x;
                if (alpha > pixels[index].a) pixels[index] = new Color(1, 1, 1, alpha);
            }
        }
        void Arc(float x, float y, float radius, float start = 0, float end = 360)
        {
            for (int i = 0; i < 24; i++)
            {
                float a = Mathf.Lerp(start, end, i / 24f) * Mathf.Deg2Rad, b = Mathf.Lerp(start, end, (i + 1) / 24f) * Mathf.Deg2Rad;
                Line(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius, x + Mathf.Cos(b) * radius, y + Mathf.Sin(b) * radius);
            }
        }
        switch (page)
        {
            case PadPage.Home:
                Line(5, 17, 16, 27); Line(16, 27, 27, 17); Line(8, 18, 8, 6); Line(8, 6, 24, 6); Line(24, 6, 24, 18);
                Line(13, 6, 13, 14); Line(13, 14, 19, 14); Line(19, 14, 19, 6); break;
            case PadPage.Lobby:
                Line(7, 5, 7, 27); Line(7, 27, 22, 27); Line(22, 27, 22, 22); Line(7, 5, 22, 5); Line(22, 5, 22, 10);
                Line(13, 16, 29, 16); Line(24, 21, 29, 16); Line(24, 11, 29, 16); break;
            case PadPage.Players:
                Arc(11, 23, 4); Arc(24, 22, 3); Line(3, 7, 3, 12); Line(3, 12, 7, 17); Line(7, 17, 15, 17); Line(15, 17, 19, 12); Line(19, 12, 19, 7);
                Line(23, 16, 27, 16); Line(27, 16, 30, 12); Line(30, 12, 30, 7); break;
            case PadPage.Checker:
                Arc(13, 19, 8); Line(19, 13, 28, 4); Line(9, 19, 12, 16); Line(12, 16, 18, 23); break;
            case PadPage.Audio:
                Line(5, 12, 10, 12); Line(10, 12, 18, 6); Line(18, 6, 18, 26); Line(18, 26, 10, 20); Line(10, 20, 5, 20); Line(5, 20, 5, 12);
                Arc(18, 16, 6, -60, 60); Arc(18, 16, 11, -60, 60); break;
            case PadPage.Media:
                Line(9, 5, 27, 16); Line(27, 16, 9, 27); Line(9, 27, 9, 5); break;
            case PadPage.Cast:
                Line(5, 7, 5, 23); Line(5, 23, 24, 23); Line(24, 23, 24, 7); Line(24, 7, 5, 7); Arc(14, 15, 5);
                Line(10, 23, 12, 27); Line(12, 27, 19, 27); Line(19, 27, 21, 23); break;
            case PadPage.Settings:
                Line(4, 8, 28, 8); Line(4, 16, 28, 16); Line(4, 24, 28, 24); Arc(11, 8, 3); Arc(22, 16, 3); Arc(13, 24, 3); break;
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "ChudPad " + page + " Icon", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(pixels); texture.Apply(false, true); return texture;
    }
}
