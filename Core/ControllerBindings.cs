// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace ChudPad.Core;

public static class ControllerBindings
{
    public static bool Open(PadHand hand, bool wand, bool leftPrimary, bool rightPrimary, bool rightSecondary) =>
        wand ? rightPrimary || rightSecondary : hand == PadHand.Left ? leftPrimary : rightPrimary;
    public static string OpenName(PadHand hand, bool wand) => wand ? "Right face" : hand == PadHand.Left ? "X" : "A";
    public static bool Talk(PadHand hand, bool wand, TalkButton input, bool leftPrimary, bool rightPrimary, bool leftGrip, bool rightGrip) =>
        input != TalkButton.KeyboardOnly && (input == TalkButton.OppositeGrip || wand
            ? hand == PadHand.Left ? rightGrip : leftGrip
            : hand == PadHand.Left ? rightPrimary : leftPrimary);
}
