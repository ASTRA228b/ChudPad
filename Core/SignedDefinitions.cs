// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.Security.Cryptography;
using System.Text;

namespace ChudPad.Core;

public sealed class SignedDefinitionEnvelope
{
    public string Payload = "", Signature = "";
}

public static class SignedDefinitions
{
    // The key is a pinned RSA SubjectPublicKeyInfo, never taken from the downloaded envelope.
    public static string? Verify(SignedDefinitionEnvelope? envelope, string publicKey)
    {
        if (envelope?.Payload == null || envelope.Signature == null || publicKey == null || envelope.Payload.Length > 350000 || envelope.Signature.Length > 2048 || publicKey.Length > 4096) return null;
        try
        {
            byte[] bytes = Convert.FromBase64String(envelope.Payload);
            if (bytes.Length > 262144) return null;
            using RSA rsa = RSA.Create();
            byte[] key = Convert.FromBase64String(publicKey);
            rsa.ImportSubjectPublicKeyInfo(key, out int used);
            if (used != key.Length || rsa.KeySize < 2048 || !rsa.VerifyData(bytes, Convert.FromBase64String(envelope.Signature), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) return null;
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException or DecoderFallbackException or PlatformNotSupportedException) { return null; }
    }
}
