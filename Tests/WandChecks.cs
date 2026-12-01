using AstraCompanions;
using ChudPad.Core;

internal static class WandChecks
{
    internal static int Run()
    {
        int count = 0;
        void Check(bool valid, string name) { if (!valid) throw new Exception(name); count++; }
        foreach (PadHand hand in Enum.GetValues<PadHand>())
        {
            Check(!ControllerBindings.Open(hand, true, true, false, false), "Wand left button never opens pad");
            Check(ControllerBindings.Open(hand, true, false, true, false), "Wand right primary opens either pad hand");
            Check(ControllerBindings.Open(hand, true, false, false, true), "Wand right secondary opens either pad hand");
            Check(ControllerBindings.Open(hand, false, hand == PadHand.Left, hand == PadHand.Right, false), "Normal opening follows selected hand");
            Check(!ControllerBindings.Talk(hand, true, TalkButton.Auto, true, true, false, false), "Wand face press does not activate microphone");
            Check(ControllerBindings.Talk(hand, true, TalkButton.Auto, false, false, hand == PadHand.Right, hand == PadHand.Left), "Wand auto talk uses opposite grip");
            Check(!ControllerBindings.Talk(hand, true, TalkButton.KeyboardOnly, true, true, true, true), "Keyboard-only mode ignores controllers");
        }
        var gate = new FaceButtonGate();
        Check(!gate.Tick(true, true, 0), "Controller connected while held stays closed");
        gate.Tick(false, true, 0);
        Check(gate.Tick(true, true, 0) && !gate.Tick(true, true, 0), "Face button toggles only once per hold");
        Check(!gate.Tick(true, true, 1), "Changing button source while held stays closed");
        gate.Tick(false, true, 1); Check(gate.Tick(true, true, 1), "New source works after release");
        gate.Tick(false, false, 1); Check(!gate.Tick(true, true, 1), "Reconnection while held stays closed");
        gate.Tick(false, true, 1); Check(gate.Tick(true, true, 1), "Reconnect works after release");
        gate.Tick(true, false, 1); Check(!gate.Tick(true, true, 1), "Reenabling VR while held stays closed");
        gate.Tick(false, true, 1); gate.Reset();
        Check(!gate.Tick(true, true, 1), "XR device change requires release");
        var defaults = PadFiles.Parse<PadSettings>("{}")!; defaults.Normalize();
        Check(defaults.VrOpening && !defaults.WandMode && defaults.TalkInput == TalkButton.Auto, "Old settings retain normal controls");
        var saved = PadFiles.Parse<PadSettings>(PadFiles.Serialize(new PadSettings { VrOpening = false, WandMode = true, TalkInput = TalkButton.KeyboardOnly }))!;
        saved.Normalize(); Check(!saved.VrOpening && saved.WandMode && saved.TalkInput == TalkButton.KeyboardOnly, "Input preferences persist");
        saved.TalkInput = (TalkButton)999; saved.Normalize(); Check(saved.TalkInput == TalkButton.Auto, "Invalid talk binding recovers");
        WandButtons.Set("ChudOS", true); WandButtons.Set("ChudPad", false);
        Check(WandButtons.Enabled, "ChudOS enables compatibility for pad");
        WandButtons.Remove("ChudOS"); Check(!WandButtons.Enabled, "Removing companion clears its contribution");
        WandButtons.Set("ChudPad", true); Check(WandButtons.Enabled, "Pad works standalone");
        WandButtons.Remove("ChudPad"); Check(!WandButtons.Enabled, "Unloading clears shared mode");
        return count;
    }
}
