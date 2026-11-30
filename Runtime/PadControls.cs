// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Libraries;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChudPad.Runtime;

internal sealed partial class PadController
{
    private VRRig? gunTarget;
    private readonly Core.SelectionGate selectionGate = new();
    private bool checkerGun;
    private Keyboard? typingKeyboard;
    private bool checkedHostedFeed;

    private void SwitchPad(bool desktopMode)
    {
        Visible = !Visible || DesktopMode != desktopMode;
        DesktopMode = desktopMode;
        selectionGate.Reset(); checkerGun = false; gunTarget = null; GunLib.SetDesktop(desktopMode);
        if (Visible) nextRefresh = nextView = 0; else GunLib.Hide();
        if (Visible && !checkedHostedFeed) { checkedHostedFeed = true; StartCoroutine(Feed.Refresh(Settings, () => { nextRefresh = nextView = 0; })); }
    }

    private void UpdatePlayerGun()
    {
        if (!Visible || !Ready || !Application.isFocused || Edit.Length > 0 || Companions.PadBridge.DesktopCaptured) { selectionGate.Reset(); if (GunLib.Enabled) GunLib.Hide(); return; }
        GunLib.SetDesktop(DesktopMode);
        bool blocked = world?.PointerOverPanel == true || DesktopPointerOverPanel();
        if (DesktopMode && Mouse.current != null) { var mouse = Mouse.current.position.ReadValue(); blocked |= AstraCompanions.DesktopPointer.Blocked(50, new Vector2(mouse.x, Screen.height - mouse.y)); }
        bool select = selectionGate.Tick(GunLib.SelectPressed, blocked);
        if (blocked) { if (GunLib.Enabled) GunLib.Hide(); return; }
        if (!GunLib.SelectPressed) { if (GunLib.Enabled) GunLib.Hide(); return; }
        gunTarget = null;
        if (GunLib.UpdateRigGun(GunLib.AimHand, true, select, ref gunTarget) && gunTarget != null)
        {
            var card = Players.Cards.FirstOrDefault(p => p.Rig == gunTarget);
            if (card == null) return;
            bool check = checkerGun || Page == Core.PadPage.Checker;
            SelectedActor = card.Actor; playerDetails = true; Page = check ? Core.PadPage.Checker : Core.PadPage.Players;
            section = check ? "evidence" : ""; evidence = 0; checkerGun = false; RefreshView();
        }
    }

    private void StartPlayerGun(bool checker = false) { gunTarget = null; selectionGate.Reset(); checkerGun = checker; Toast("Point at a player, then click or pull the trigger."); }

    private void HandleTyping()
    {
        var keyboard = Keyboard.current;
        BindTyping(Visible && Edit.Length > 0 && world?.Displayed == true ? keyboard : null);
        if (!Visible || keyboard == null || !Application.isFocused) return;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (Edit.Length > 0) Edit = "";
            else Visible = false;
            RefreshView(); return;
        }
        if (typingKeyboard == null) return;
        if (keyboard.enterKey.wasPressedThisFrame) { CommitEdit(); RefreshView(); }
        else if (keyboard.backspaceKey.wasPressedThisFrame) Handle("backspace");
        else if (keyboard.ctrlKey.isPressed && keyboard.vKey.wasPressedThisFrame) Handle("paste");
    }

    private void BindTyping(Keyboard? keyboard)
    {
        if (typingKeyboard == keyboard) return;
        if (typingKeyboard != null) typingKeyboard.onTextInput -= Typed;
        typingKeyboard = keyboard;
        if (typingKeyboard != null) typingKeyboard.onTextInput += Typed;
    }

    private void Typed(char value)
    {
        if (!char.IsControl(value) && typingKeyboard?.ctrlKey.isPressed != true) Type(value.ToString());
    }
}
