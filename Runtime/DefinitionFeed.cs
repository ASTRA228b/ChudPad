// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.Collections;
using System.IO;
using ChudPad.Core;
using UnityEngine.Networking;

namespace ChudPad.Runtime;

internal sealed class DefinitionFeed : IDisposable
{
    internal DefinitionSet Current = new();
    internal string Status = "Built-in definitions";
    internal bool Busy;
    private UnityWebRequest? request;
    private float lastRequest = -1000;
    private static string FeedUrl(PadSettings settings) => settings.DefinitionsUrl.Length == 0 ? HostedDefinitions.Url : settings.DefinitionsUrl;
    private static string FeedKey(PadSettings settings) => settings.DefinitionsPublicKey.Length == 0 ? HostedDefinitions.PublicKey : settings.DefinitionsPublicKey;

    internal void Load(PadSettings settings)
    {
        using Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream("ChudPad.definitions.json")!;
        using StreamReader reader = new(stream);
        var builtin = PadFiles.Parse<DefinitionSet>(reader.ReadToEnd());
        if (builtin?.Valid() != true) throw new InvalidDataException("Built-in definitions failed validation.");
        Current = builtin;
        try
        {
            var cached = PadFiles.Read<SignedDefinitionEnvelope>("definitions.signed.json", 360000);
            string? payload = SignedDefinitions.Verify(cached, FeedKey(settings));
            var document = payload == null ? null : PadFiles.Parse<DefinitionSet>(payload);
            if (document?.Valid() == true) { Current = document; Status = "Verified cached definitions"; }
        }
        catch { Status = "Built-in definitions (cache unavailable)"; }
    }

    internal IEnumerator Refresh(PadSettings settings, Action done)
    {
        if (Busy) yield break;
        if (!Uri.TryCreate(FeedUrl(settings), UriKind.Absolute, out Uri? endpoint) || endpoint.Scheme != "https" || endpoint.UserInfo.Length > 0 || FeedKey(settings).Length == 0)
        { Status = "Cloud definitions need a hosted HTTPS feed and pinned public key. Built-in checks remain available."; done(); yield break; }
        if (UnityEngine.Time.unscaledTime - lastRequest < 60) { Status = "Please wait a minute before refreshing again."; done(); yield break; }
        lastRequest = UnityEngine.Time.unscaledTime;
        Busy = true;
        var payload = new FeedDownload();
        using UnityWebRequest active = new(endpoint, "GET") { downloadHandler = payload };
        request = active; active.timeout = 15; active.redirectLimit = 0;
        try
        {
            var operation = active.SendWebRequest();
            while (!operation.isDone)
            {
                if (active.downloadedBytes > 360000) { active.Abort(); Status = "Definition download exceeded its size limit."; yield break; }
                yield return null;
            }
            if (payload.Buffer.Overflow) { Status = "Definition download exceeded its size limit."; yield break; }
            if (active.result != UnityWebRequest.Result.Success) { Status = "Definition service unavailable. Keeping current definitions."; yield break; }
            try
            {
                var envelope = PadFiles.Parse<SignedDefinitionEnvelope>(payload.Buffer.Text(), 360000);
                string? text = SignedDefinitions.Verify(envelope, FeedKey(settings));
                var document = text == null ? null : PadFiles.Parse<DefinitionSet>(text);
                if (document?.Valid() != true) { Status = "Rejected invalid or unsigned definitions. Keeping current definitions."; yield break; }
                PadFiles.Write("definitions.signed.json", envelope!);
                Current = document; Status = "Verified definitions " + Current.Revision;
            }
            catch { Status = "Definition data could not be validated or saved."; }
        }
        finally { Busy = false; request = null; done(); }
    }
    public void Dispose() { request?.Abort(); request?.Dispose(); request = null; Busy = false; }

    private sealed class FeedDownload : DownloadHandlerScript
    {
        internal readonly DownloadBuffer Buffer = new(360000);
        internal FeedDownload() : base(new byte[8192]) { }
        protected override bool ReceiveData(byte[] data, int dataLength) => Buffer.Append(data, dataLength);
    }
}
