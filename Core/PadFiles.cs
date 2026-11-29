// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using Newtonsoft.Json;

namespace ChudPad.Core;

internal static class PadFiles
{
    internal static string Root = "";
    private static readonly JsonSerializerSettings Json = new() { TypeNameHandling = TypeNameHandling.None, MaxDepth = 24, MissingMemberHandling = MissingMemberHandling.Ignore };
    internal static T? Read<T>(string file, int limit = 262144)
    {
        string path = Path.Combine(Root, file);
        if (!File.Exists(path) || new FileInfo(path).Length > limit) return default;
        return JsonConvert.DeserializeObject<T>(File.ReadAllText(path), Json);
    }
    internal static T? Parse<T>(string text, int limit = 262144) => text.Length > limit ? default : JsonConvert.DeserializeObject<T>(text, Json);
    internal static string Serialize(object value) => JsonConvert.SerializeObject(value, Formatting.Indented, Json);
    internal static void Write(string file, object value) => WriteText(file, Serialize(value));
    internal static void WriteText(string file, string text)
    {
        string path = Path.Combine(Root, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + ".tmp";
        File.WriteAllText(temp, text);
        if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
    }
}
