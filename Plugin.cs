// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using BepInEx;
using ChudPad.Runtime;

namespace ChudPad;

[BepInPlugin(Id, "ChudPad", "0.0.1")]
public sealed class Plugin : BaseUnityPlugin
{
    public const string Id = "Astra.Mods.ChudPad";
    internal const string Build = "0.0.1-beta.1";
    private PadController? pad;

    private void Awake()
    {
        pad = gameObject.AddComponent<PadController>();
        pad.Initialize(Logger);
    }

    private void OnDestroy()
    {
        if (pad != null) Destroy(pad);
    }
}
