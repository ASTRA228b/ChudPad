// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public enum PalmAxis { Side, Height, Distance, Pitch, Yaw, Roll, Size }

public sealed class PalmSettings
{
    public float Side, Height, Distance, Pitch, Yaw, Roll;
    public float Size = 1;
    public void Normalize()
    {
        Side = Limit(Side, -.15f, .4f); Height = Limit(Height, -.4f, .4f); Distance = Limit(Distance, -.06f, .4f);
        Pitch = Limit(Pitch, -90, 90); Yaw = Limit(Yaw, -90, 90); Roll = Limit(Roll, -90, 90); Size = Limit(Size, .5f, 1.5f, 1);
    }
    public float Value(PalmAxis axis) => axis switch { PalmAxis.Side => Side, PalmAxis.Height => Height, PalmAxis.Distance => Distance, PalmAxis.Pitch => Pitch, PalmAxis.Yaw => Yaw, PalmAxis.Roll => Roll, _ => Size };
    public void Adjust(PalmAxis axis, int direction, bool fine)
    {
        float step = axis == PalmAxis.Size ? fine ? .01f : .05f : axis >= PalmAxis.Pitch ? fine ? 1 : 5 : fine ? .0025f : .01f;
        float value = Value(axis) + Math.Sign(direction) * step;
        switch (axis)
        {
            case PalmAxis.Side: Side = value; break;
            case PalmAxis.Height: Height = value; break;
            case PalmAxis.Distance: Distance = value; break;
            case PalmAxis.Pitch: Pitch = value; break;
            case PalmAxis.Yaw: Yaw = value; break;
            case PalmAxis.Roll: Roll = value; break;
            case PalmAxis.Size: Size = value; break;
        }
        Normalize();
    }
    private static float Limit(float value, float min, float max, float fallback = 0) => float.IsNaN(value) || float.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
}
