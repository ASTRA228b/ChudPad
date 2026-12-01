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
    private bool wasSelect;
    private readonly AstraCompanions.FaceButtonGate openButton = new();
    internal void Initialize() { InputDevices.deviceConnected += Changed; InputDevices.deviceDisconnected += Changed; }
    internal void Dispose() { InputDevices.deviceConnected -= Changed; InputDevices.deviceDisconnected -= Changed; }
    private void Changed(UnityEngine.XR.InputDevice device) => openButton.Reset();
    internal void Tick(PadSettings settings, bool typing)
    {
        var hand = settings.Hand;
        bool ready = ControllerInputPoller.instance != null;
        bool wand = AstraCompanions.WandButtons.Enabled;
        bool held = ready && ControllerBindings.Open(hand, wand, InputLib.LeftControllerXButton, InputLib.RightControllerAButton, InputLib.RightControllerBButton);
        VrToggle = openButton.Tick(held, ready && settings.VrOpening, (wand ? 2 : 0) + (int)hand);
        DesktopToggle = !typing && Application.isFocused && Keyboard.current?.oKey.wasPressedThisFrame == true;
        bool trigger = ready && (hand == PadHand.Left ? InputLib.RightTrigger : InputLib.LeftTrigger);
        Select = trigger && !wasSelect;
        wasSelect = trigger;
        Ptt = ready && ControllerBindings.Talk(hand, wand, settings.TalkInput, InputLib.LeftControllerXButton, InputLib.RightControllerAButton, InputLib.LeftGrab, InputLib.RightGrab) || Application.isFocused && Keyboard.current?.vKey.isPressed == true;
    }
}
