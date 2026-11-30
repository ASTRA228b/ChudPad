// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.Reflection;
using GorillaNetworking;
using UnityEngine;

namespace ChudPad.Runtime;

internal static class JoinZoneStatus
{
    private static readonly FieldInfo? NativeBlock = typeof(GorillaNetworkJoinTrigger).GetField("triggerJoinsDisabled", BindingFlags.NonPublic | BindingFlags.Static);
    internal static string Read()
    {
        var zones = UnityEngine.Object.FindObjectsByType<GorillaNetworkJoinTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int active = zones.Count(z => z != null && z.isActiveAndEnabled);
        var player = GorillaTagger.Instance;
        var colliders = player != null ? player.GetComponents<Collider>() : Array.Empty<Collider>();
        string blocked = NativeBlock?.GetValue(null) is bool value ? value ? "On" : "Off" : "Unknown";
        return "Join zones: " + active + "/" + zones.Length + " active\nGame join block: " + blocked + "\nPlayer colliders: " + colliders.Count(c => c.enabled) + "/" + colliders.Length + " enabled\nNetwork: " + (NetworkSystem.Instance != null ? NetworkSystem.Instance.netState.ToString() : "Unavailable");
    }
}
