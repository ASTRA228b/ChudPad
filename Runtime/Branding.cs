// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using UnityEngine;

namespace ChudPad.Runtime;

internal sealed partial class PadController
{
    private readonly Dictionary<Core.PadPage, Texture2D> tabTextures = new();
    internal Texture2D TabTexture(Core.PadPage page)
    {
        if (!tabTextures.TryGetValue(page, out Texture2D? texture)) tabTextures[page] = texture = TabArtwork.Create(page);
        return texture;
    }
    private void DisposeTabTextures() { foreach (var texture in tabTextures.Values) if (texture != null) Destroy(texture); tabTextures.Clear(); }
    private Texture2D? logo;
    private bool logoLoaded;
    internal Texture2D? Logo
    {
        get
        {
            if (logoLoaded) return logo;
            logoLoaded = true;
            using Stream? stream = typeof(Plugin).Assembly.GetManifestResourceStream("ChudPad.ChudGPT.png");
            if (stream == null) return null;
            using var bytes = new MemoryStream(); stream.CopyTo(bytes);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(texture, bytes.ToArray())) { Destroy(texture); return null; }
            texture.name = "ChudGPT Logo"; texture.wrapMode = TextureWrapMode.Clamp;
            logo = texture; return logo;
        }
    }
}
