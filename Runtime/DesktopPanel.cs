// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChudPad.Runtime;

internal sealed partial class PadController
{
    private Rect desktop = new(110, 35, 480, 760);
    private Vector2 textScroll;
    private float desktopBodyHeight = 150;
    private string desktopViewKey = "";
    private string? desktopCommand;
    private PadPage? desktopPage;
    private static readonly string[] Pages = Enum.GetNames(typeof(PadPage));
    private GUIStyle? windowStyle, labelStyle, headingStyle, buttonStyle, inputStyle, tabLabelStyle, tabSelectedStyle, sidebarStyle, tabNormalStyle;
    private readonly List<Texture2D> guiTextures = new();

    private void OnGUI()
    {
        if (!Visible || !DesktopMode || log == null || world?.Displayed == true) return;
        if (windowStyle == null) BuildStyles();
        if (Event.current.type == EventType.Layout)
        {
            float preferred = labelStyle!.CalcHeight(new GUIContent(View.Text), PortraitLayout.Content.Width) + 8;
            desktopBodyHeight = View.Preview != null ? 110 : Mathf.Clamp(preferred, 70, PortraitLayout.Content.Height);
            float extent = Edit.Length > 0 ? 180 : View.Preview != null ? 266 : desktopBodyHeight;
            desktop.height = PortraitLayout.PanelHeight(PortraitLayout.Rows(View.Actions.Count, View.ListActions), extent, preferred > desktopBodyHeight);
        }
        Matrix4x4 previous = GUI.matrix;
        float scale = Mathf.Min(1f, Mathf.Min(Screen.width / 620f, Screen.height / 830f));
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
        try
        {
            desktop.x = Mathf.Clamp(desktop.x, PortraitLayout.TabOutset + 4, Mathf.Max(PortraitLayout.TabOutset + 4, Screen.width / scale - desktop.width));
            desktop.y = Mathf.Clamp(desktop.y, 0, Mathf.Max(0, Screen.height / scale - desktop.height));
            desktop = GUI.Window(919103, desktop, DesktopWindow, "", windowStyle!);
            DesktopTabs();
        }
        finally { GUI.matrix = previous; }
    }
    private void BuildStyles()
    {
        Texture2D Solid(string hex)
        {
            var texture = new Texture2D(1, 1); texture.SetPixel(0, 0, WorldPanel.Parse(hex)); texture.Apply(); guiTextures.Add(texture); return texture;
        }
        windowStyle = new GUIStyle(GUI.skin.window) { fontSize = 16, padding = new RectOffset(18, 18, 10, 12), border = new RectOffset() };
        windowStyle.normal.background = Solid(Theme.Background); windowStyle.normal.textColor = WorldPanel.Parse(Theme.Muted);
        windowStyle.onNormal = windowStyle.normal;
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, richText = false };
        labelStyle.normal.textColor = WorldPanel.Parse(Theme.Text);
        headingStyle = new GUIStyle(labelStyle) { fontSize = 25, fontStyle = FontStyle.Bold };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 16, richText = false, wordWrap = true, margin = new RectOffset(4, 4, 4, 4), padding = new RectOffset(8, 8, 8, 8), border = new RectOffset() };
        buttonStyle.normal.background = Solid(Theme.Panel); buttonStyle.normal.textColor = WorldPanel.Parse(Theme.Text);
        buttonStyle.hover.background = Solid(Theme.GradientEnd); buttonStyle.hover.textColor = WorldPanel.Parse(Theme.Text);
        buttonStyle.active.background = Solid(Theme.Pressed); buttonStyle.active.textColor = WorldPanel.Parse(Theme.Text);
        buttonStyle.focused.background = buttonStyle.normal.background; buttonStyle.focused.textColor = buttonStyle.normal.textColor;
        buttonStyle.onNormal.background = buttonStyle.active.background; buttonStyle.onNormal.textColor = buttonStyle.normal.textColor;
        buttonStyle.onHover.background = buttonStyle.hover.background; buttonStyle.onHover.textColor = buttonStyle.normal.textColor;
        buttonStyle.onActive.background = buttonStyle.active.background; buttonStyle.onActive.textColor = buttonStyle.normal.textColor;
        buttonStyle.onFocused.background = buttonStyle.active.background; buttonStyle.onFocused.textColor = buttonStyle.normal.textColor;
        tabSelectedStyle = new GUIStyle(buttonStyle); tabSelectedStyle.normal.background = buttonStyle.hover.background;
        sidebarStyle = new GUIStyle(windowStyle); sidebarStyle.normal.background = buttonStyle.normal.background;
        tabNormalStyle = new GUIStyle(buttonStyle); tabNormalStyle.normal.background = windowStyle.normal.background;
        tabLabelStyle = new GUIStyle(labelStyle) { fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        inputStyle = new GUIStyle(GUI.skin.textArea) { fontSize = 21, wordWrap = true, richText = false };
        inputStyle.normal.textColor = WorldPanel.Parse(Theme.Text); inputStyle.normal.background = Solid(Theme.Panel);
        inputStyle.focused.textColor = WorldPanel.Parse(Theme.Text); inputStyle.focused.background = inputStyle.normal.background;
    }
    private void DesktopWindow(int id)
    {
        if (desktopViewKey != View.Key) { desktopViewKey = View.Key; textScroll = Vector2.zero; }
        GUILayout.BeginHorizontal(GUILayout.Height(42));
        if (Logo != null) GUI.DrawTexture(GUILayoutUtility.GetRect(36, 36, GUILayout.Width(36)), Logo, ScaleMode.ScaleToFit);
        GUILayout.Label("ChudPad", headingStyle, GUILayout.Height(42));
        if (GUILayout.Button("Close", buttonStyle, GUILayout.Width(68), GUILayout.Height(32))) Visible = false;
        GUILayout.EndHorizontal();
        GUILayout.Space(8);
        if (Edit.Length > 0)
        {
            Draft = GUILayout.TextArea(Draft, Edit == "room" ? 10 : Edit == "feed-key" ? 4096 : 500, inputStyle, GUILayout.Height(128));
            GUILayout.Label("Type or paste", labelStyle, GUILayout.Height(24));
        }
        else
        {
            textScroll = GUILayout.BeginScrollView(textScroll, GUILayout.Height(desktopBodyHeight));
            GUILayout.Label(View.Text, labelStyle, GUILayout.ExpandWidth(true));
            GUILayout.EndScrollView();
            if (View.Preview != null)
            {
                Rect preview = GUILayoutUtility.GetRect(0, 146, GUILayout.ExpandWidth(true));
                GUI.DrawTexture(preview, View.Preview, ScaleMode.ScaleToFit);
            }
        }
        GUILayout.Space(8);
        for (int i = 0; i < View.Actions.Count; i++)
        {
            bool full = i < View.ListActions;
            bool start = full || (i - View.ListActions) % 2 == 0;
            if (start) GUILayout.BeginHorizontal();
            var action = View.Actions[i]; GUI.enabled = action.Enabled;
            bool clicked = GUILayout.Button(action.Label, buttonStyle, GUILayout.Width(full ? 436 : 214), GUILayout.Height(32)); GUI.enabled = true;
            if (clicked) desktopCommand = action.Command;
            if (full || (i - View.ListActions) % 2 == 1 || i == View.Actions.Count - 1) GUILayout.EndHorizontal();
        }
        GUILayout.FlexibleSpace();
        GUILayout.Label(HasNotice ? View.Footer : "v" + Plugin.Build, labelStyle, GUILayout.Height(30));
        GUI.DragWindow();
    }
    private void DesktopTabs()
    {
        var rail = PortraitLayout.Sidebar;
        GUI.Box(new Rect(desktop.x + rail.X, desktop.y + rail.Y, rail.Width, rail.Height), GUIContent.none, sidebarStyle!);
        for (int i = 0; i < Pages.Length; i++)
        {
            var box = PortraitLayout.Nav(i);
            var rect = new Rect(desktop.x + box.X, desktop.y + box.Y, box.Width, box.Height);
            if (GUI.Button(rect, new GUIContent("", Pages[i]), i == (int)Page ? tabSelectedStyle : tabNormalStyle)) desktopPage = (PadPage)i;
            Color tint = GUI.color; GUI.color = WorldPanel.Parse(i == (int)Page ? Theme.Accent : Theme.Text);
            GUI.DrawTexture(new Rect(rect.x + 26, rect.y + 2, 28, 28), TabTexture((PadPage)i), ScaleMode.ScaleToFit);
            GUI.color = tint;
            GUI.Label(new Rect(rect.x + 2, rect.y + 31, rect.width - 4, 16), Pages[i], tabLabelStyle);
        }
    }
    private void ApplyDesktopCommands()
    {
        if (desktopPage.HasValue) { var page = desktopPage.Value; desktopPage = null; Navigate(page); }
        if (desktopCommand != null) { string command = desktopCommand; desktopCommand = null; Handle(command); }
    }
    private bool DesktopPointerOverPanel()
    {
        if (!DesktopMode || world?.Displayed == true || Mouse.current == null) return false;
        float scale = Mathf.Min(1f, Mathf.Min(Screen.width / 620f, Screen.height / 830f));
        if (scale <= 0) return false;
        Vector2 mouse = Mouse.current.position.ReadValue();
        var point = new Vector2(mouse.x / scale, (Screen.height - mouse.y) / scale);
        var rail = PortraitLayout.Sidebar;
        return desktop.Contains(point) || new Rect(desktop.x + rail.X, desktop.y + rail.Y, rail.Width, rail.Height).Contains(point);
    }
    private void InvalidateGui() { DisposeGui(); windowStyle = null; }
    private void DisposeGui()
    {
        foreach (Texture2D texture in guiTextures) if (texture != null) Destroy(texture);
        guiTextures.Clear();
    }
}
