// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Core;
using ChudPad.Libraries;
using Photon.Pun;
using Photon.Realtime;
using Photon.Voice.Unity;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChudPad.Runtime;

internal sealed class PlayerCard
{
    internal int Actor;
    internal string UserId = "", Name = "", Platform = "Unknown", PlatformSource = "Unavailable", ReportedFps = "Unavailable";
    internal bool Local, Tagged, Speaking;
    internal AudioSource? Voice;
    internal VRRig? Rig;
    internal Color Color = Color.gray;
    internal Dictionary<string, string> Properties = new();
    internal ClientObservation[] Observations = Array.Empty<ClientObservation>();
    internal string[] Unmatched = Array.Empty<string>();
}

internal sealed class PlayerDirectory
{
    internal readonly List<PlayerCard> Cards = new();
    internal readonly Queue<string> History = new();
    private readonly Dictionary<string, string> fingerprints = new();
    private VRRig[] rigs = Array.Empty<VRRig>();
    private float nextRigs;
    private static readonly FieldInfo? Fps = typeof(VRRig).GetField("fps", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private object? room;
    private DefinitionSet? indexedDefinitions;
    private MarkerIndex? markerIndex;
    internal bool Refresh(DefinitionSet definitions)
    {
        if (!ReferenceEquals(indexedDefinitions, definitions)) { indexedDefinitions = definitions; markerIndex = new MarkerIndex(definitions); }
        bool changed = !ReferenceEquals(room, PhotonNetwork.CurrentRoom);
        if (changed) { room = PhotonNetwork.CurrentRoom; Cards.Clear(); History.Clear(); fingerprints.Clear(); nextRigs = 0; }
        if (Time.unscaledTime >= nextRigs)
        {
            nextRigs = Time.unscaledTime + 2f;
            rigs = VRRigCache.ActiveRigs?.Where(r => r != null).ToArray() ?? Array.Empty<VRRig>();
        }
        Cards.Clear();
        foreach (Player player in PhotonNetwork.PlayerList.OrderBy(p => p.ActorNumber).Take(64))
        {
            VRRig? rig = rigs.FirstOrDefault(r => r != null && r.Creator != null && r.Creator.ActorNumber == player.ActorNumber);
            var card = new PlayerCard { Actor = player.ActorNumber, UserId = player.UserId ?? "", Name = PadSettings.Trim(player.NickName, 40), Local = player.IsLocal, Rig = rig, Color = rig != null ? rig.playerColor : Color.gray };
            var values = new List<KeyValuePair<string, object>>();
            foreach (object key in player.CustomProperties.Keys)
                if (key is string name && name.Length <= 128 && values.Count < 256) values.Add(new(name, player.CustomProperties[key]));
            card.Properties = ClientChecker.BoundedProperties(values);
            card.Observations = markerIndex!.Inspect(card.Properties);
            card.Unmatched = markerIndex.Unmatched(card.Properties);
            Speaker? speaker = rig != null ? rig.GetComponentInChildren<Speaker>(true) : null;
            card.Voice = speaker != null ? speaker.GetComponent<AudioSource>() : null;
            card.Speaking = speaker != null && speaker.IsPlaying;
            // Use the game's platform field when exposed, not cosmetics or arbitrary property-count guesses.
            card.Properties.TryGetValue("platform", out string? advertisedPlatform);
            var platform = PlatformInfo.Read(rig?.Creator?.Platform, advertisedPlatform);
            card.Platform = platform.Name; card.PlatformSource = platform.Source;
            if (card.Properties.TryGetValue("fps", out string? fps) && int.TryParse(fps, out int rate) && rate is > 0 and < 2000) card.ReportedFps = rate + " (advertised, unverified)";
            else if (rig != null && Fps?.GetValue(rig) is int nativeRate && nativeRate is > 0 and < 2000) card.ReportedFps = nativeRate + " (game-reported, unverified)";
            if (rig?.Creator != null && GorillaGameManager.instance is GorillaTagManager tag) card.Tagged = tag.LocalIsTagged(rig.Creator);
            Cards.Add(card);
            string id = player.ActorNumber.ToString();
            string fingerprint = string.Join("|", card.Observations.OrderBy(o => o.RuleId, StringComparer.Ordinal).Select(o => o.RuleId + ":" + o.Value));
            if (fingerprints.TryGetValue(id, out string? previous) && previous == fingerprint) continue;
            fingerprints[id] = fingerprint;
            if (fingerprint.Length == 0) continue;
            History.Enqueue(DateTime.Now.ToString("HH:mm:ss") + " " + card.Name + ": " + string.Join(", ", ClientChecker.Names(card.Observations)));
            while (History.Count > 60) History.Dequeue();
        }
        return changed;
    }
    internal PlayerCard? Find(int actor) => Cards.FirstOrDefault(p => p.Actor == actor);
}
