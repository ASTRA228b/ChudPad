// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.Text;

namespace ChudPad.Core;

public sealed class DownloadBuffer
{
    private readonly byte[] bytes;
    public int Count { get; private set; }
    public bool Overflow { get; private set; }
    public DownloadBuffer(int limit) => bytes = new byte[limit is > 0 and <= 360000 ? limit : throw new ArgumentOutOfRangeException(nameof(limit))];
    public bool Append(byte[] data, int count)
    {
        if (Overflow || data == null || count < 0 || count > data.Length || count > bytes.Length - Count) { Overflow = true; return false; }
        Buffer.BlockCopy(data, 0, bytes, Count, count); Count += count; return true;
    }
    public string Text() => new UTF8Encoding(false, true).GetString(bytes, 0, Count);
}
