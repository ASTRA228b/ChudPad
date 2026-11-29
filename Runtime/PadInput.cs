// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using ChudPad.Libraries;

namespace ChudPad.Runtime;

internal sealed class PadInput
{
    internal bool DesktopToggle, VrToggle, Select, Ptt;
    private bool wasOpen, wasSelect;
    internal void Tick(PadHand hand, bool typing)
    {
        bool ready = ControllerInputPoller.instance != null;
        bool held = ready && (hand == PadHand.Left ? InputLib.LeftControllerYButton : InputLib.RightControllerBButton);
        VrToggle = held && !wasOpen;
        DesktopToggle = !typing && Application.isFocused && Keyboard.current?.oKey.wasPressedThisFrame == true;
        wasOpen = held;
        bool trigger = ready && (hand == PadHand.Left ? InputLib.RightTrigger : InputLib.LeftTrigger);
        Select = trigger && !wasSelect;
        wasSelect = trigger;
        Ptt = ready && (hand == PadHand.Left ? InputLib.RightControllerAButton : InputLib.LeftControllerXButton) || Application.isFocused && Keyboard.current?.vKey.isPressed == true;
    }
}
