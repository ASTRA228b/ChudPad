// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.Collections;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace AstraCompanions;

internal sealed class CompanionCloud : IDisposable
{
    internal const string Site = "https://chudgpt-landing.vercel.app";
    internal bool Busy, SigningIn;
    internal string Status = "Not signed in", Code = "";
    private string token = "";
    private float expires;
    private int generation;
    private UnityWebRequest? current;
    internal bool SignedIn => token.Length > 0 && Time.unscaledTime < expires;
    internal IEnumerator Call(object data, Action<JObject> done)
    {
        if (Busy) yield break;
        Busy = true;
        using var request = new UnityWebRequest(Site + "/api/companions/v1", "POST");
        current = request;
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data, new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.None, MaxDepth = 8 })));
        var download = new CloudDownload(); request.downloadHandler = download;
        request.SetRequestHeader("Content-Type", "application/json");
        if (SignedIn) request.SetRequestHeader("Authorization", "Device " + token);
        request.timeout = 15; request.redirectLimit = 0;
        JObject result;
        try
        {
            yield return request.SendWebRequest();
            try
            {
                using var reader = new JsonTextReader(new System.IO.StringReader(download.Text)) { MaxDepth = 12 };
                result = JObject.Load(reader);
                if (request.result != UnityWebRequest.Result.Success || download.Overflow) throw new InvalidOperationException();
            }
            catch { Status = request.responseCode == 401 ? "Sign in again" : "Cloud request unavailable"; yield break; }
        }
        finally { current = null; Busy = false; }
        done(result);
    }
    internal IEnumerator SignIn()
    {
        if (Busy || SigningIn) yield break;
        token = ""; expires = 0;
        SigningIn = true; int attempt = ++generation; string poll = "";
        try
        {
            yield return Call(new { Action = "DeviceStart" }, result => { Code = (string?)result["Code"] ?? ""; poll = (string?)result["PollToken"] ?? ""; });
            if (poll.Length != 43 || Code.Length != 10) yield break;
            Status = "Enter code " + Code + " on the website";
            Application.OpenURL(Site + "/companions");
            float deadline = Time.unscaledTime + 600;
            while (attempt == generation && Time.unscaledTime < deadline)
            {
                yield return new WaitForSecondsRealtime(3);
                yield return Call(new { Action = "DevicePoll", PollToken = poll }, result =>
                {
                    if (attempt != generation || result["Token"]?.Type != JTokenType.String) return;
                    token = (string)result["Token"]!; expires = Time.unscaledTime + 3500; Status = "Signed in"; Code = "";
                });
                if (SignedIn) yield break;
            }
            if (attempt == generation) { Code = ""; Status = "Sign-in expired"; }
        }
        finally { SigningIn = false; }
    }
    internal void SignOut() { generation++; token = ""; expires = 0; Code = ""; Status = "Signed out"; current?.Abort(); }
    public void Dispose() { SignOut(); }
    private sealed class CloudDownload : DownloadHandlerScript
    {
        private readonly byte[] bytes = new byte[32768];
        private int count;
        internal bool Overflow;
        internal string Text => Encoding.UTF8.GetString(bytes, 0, count);
        internal CloudDownload() : base(new byte[4096]) { }
        protected override bool ReceiveData(byte[] data, int length)
        {
            if (data == null || length < 0 || length > data.Length || count + length > bytes.Length) { Overflow = true; return false; }
            Buffer.BlockCopy(data, 0, bytes, count, length); count += length; return true;
        }
    }
}
