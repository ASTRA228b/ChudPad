// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using ChudPad.Libraries;
using Object = UnityEngine.Object;

namespace ChudPad.Runtime;

internal sealed class PadTouch : MonoBehaviour
{
    internal Action? Press;
    internal Image? Image;
    internal Color Normal, Active;
    internal bool Usable = true;
}

internal sealed class WorldPanel : IDisposable
{
    private readonly PadController owner;
    private readonly GameObject root;
    private readonly Font font;
    private readonly Text title, body, footer, editor;
    private readonly RectTransform bodyViewport;
    private readonly List<PadTouch> contentButtons = new();
    private readonly Text scrollStatus;
    private float bodyScroll, bodyLimit, bodyVisibleHeight;
    private string contentKey = "";
    private readonly Image background, sidebar, sidebarBorder, contentCard, panelEdge, panelShadow, activeMarker;
    private readonly Texture2D cornerTexture;
    private readonly Sprite cornerSprite;
    private readonly RawImage header;
    private readonly RawImage preview;
    private readonly GameObject notice;
    private readonly Text noticeText;
    private readonly Image noticeBackground;
    private readonly PadTouch[] nav = new PadTouch[8], actions = new PadTouch[8];
    private readonly Text[] actionText = new Text[8];
    private readonly RawImage[] tabIcons = new RawImage[8];
    private float panelHeight = PortraitLayout.Height;
    private readonly List<PadTouch> keyboard = new();
    private readonly GameObject keys;
    private readonly GameObject pointer;
    private readonly Image contactPointer;
    private readonly FingerPressGate fingerPress = new();
    private Transform? palmHand;
    private Quaternion palmRotation = Quaternion.identity;
    private Quaternion palmBase = Quaternion.identity;
    private Vector3 palmOffset;
    private Material? pointerMaterial;
    private Material? contactMaterial;
    private Texture2D? gradient;
    private PadTouch? pressed;
    private float releaseAt;
    private float nextClick;
    private bool pinned;
    private Camera? desktopCamera;
    private bool desktopPose;
    internal bool IsAlive => root != null && notice != null && pointer != null;
    internal bool Displayed => IsAlive && root.activeSelf;
    internal bool PointerOverPanel { get; private set; }

    internal WorldPanel(PadController controller)
    {
        owner = controller;
        cornerTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            float dx = Mathf.Max(Mathf.Abs(x - 15.5f) - 6, 0), dy = Mathf.Max(Mathf.Abs(y - 15.5f) - 6, 0);
            cornerTexture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(10 - Mathf.Sqrt(dx * dx + dy * dy))));
        }
        cornerTexture.Apply(false, true);
        cornerSprite = Sprite.Create(cornerTexture, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
        root = new GameObject("ChudPad Surface", typeof(RectTransform), typeof(Canvas));
        Object.DontDestroyOnLoad(root);
        root.SetActive(false);
        root.layer = 5;
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = 25;
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(PortraitLayout.Width, PortraitLayout.Height);
        root.transform.localScale = Vector3.one * .0005f;
        try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch { font = Font.CreateDynamicFontFromOSFont("Segoe UI", 20); }
        panelShadow = Image("Panel Shadow", root.transform, 5, 7, PortraitLayout.Width, PortraitLayout.Height);
        panelEdge = Image("Panel Frame", root.transform, -2, -2, PortraitLayout.Width + 4, PortraitLayout.Height + 4);
        background = Image("Surface", root.transform, 0, 0, PortraitLayout.Width, PortraitLayout.Height);
        header = new GameObject("Header", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        header.transform.SetParent(root.transform, false); Place(header.rectTransform, 18, 64, 444, 2); header.raycastTarget = false;
        var logo = new GameObject("ChudGPT Logo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        logo.transform.SetParent(root.transform, false); Place(logo.rectTransform, 18, 12, 40, 40);
        logo.texture = owner.Logo; logo.raycastTarget = false; logo.enabled = logo.texture != null;
        title = Text("Title", root.transform, 68, 12, 310, 42, 26);
        title.fontStyle = FontStyle.Bold;
        contentButtons.Add(Button("Close", root.transform, 394, 15, 68, 34, () => owner.Handle("close"), out _));
        contentCard = Image("Status Card", root.transform, 12, 72, 456, 90);
        bodyViewport = new GameObject("Content View", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        bodyViewport.SetParent(root.transform, false);
        var content = PortraitLayout.Content;
        Place(bodyViewport, content.X, content.Y, content.Width, content.Height);
        body = Text("Content", bodyViewport, 0, 0, 444, 228, 20);
        var status = PortraitLayout.Footer;
        footer = Text("Status", root.transform, status.X, status.Y, status.Width, status.Height, 14);
        editor = Text("Entry", root.transform, 18, 78, 444, 64, 22);
        contentButtons.Add(Button("Up", root.transform, 18, 310, 74, 24, () => ScrollContent(-180), out _));
        contentButtons.Add(Button("Down", root.transform, 388, 310, 74, 24, () => ScrollContent(180), out _));
        scrollStatus = Text("Content Position", root.transform, 102, 310, 276, 24, 14);
        scrollStatus.alignment = TextAnchor.MiddleCenter;
        preview = new GameObject("Camera Preview", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        preview.transform.SetParent(root.transform, false); Place(preview.rectTransform, 110, 200, 260, 146); preview.raycastTarget = false;
        var rail = PortraitLayout.Sidebar;
        sidebarBorder = Image("Navigation Border", root.transform, rail.X - 2, rail.Y - 2, rail.Width + 4, rail.Height + 4);
        sidebar = Image("Navigation Panel", root.transform, rail.X, rail.Y, rail.Width, rail.Height);
        activeMarker = Image("Active Page", sidebar.transform, 3, 12, 3, 30);
        foreach (PadPage page in Enum.GetValues(typeof(PadPage)))
        {
            int i = (int)page;
            var box = PortraitLayout.Nav(i);
            nav[i] = Button(page.ToString(), sidebar.transform, box.X - rail.X, box.Y - rail.Y, box.Width, box.Height, () => owner.Navigate(page), out Text caption);
            caption.fontSize = 13; Place(caption.rectTransform, 2, 31, box.Width - 4, 16);
            var icon = new GameObject(page + " Icon", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            icon.transform.SetParent(nav[i].transform, false); Place(icon.rectTransform, 26, 2, 28, 28);
            icon.texture = owner.TabTexture(page); icon.raycastTarget = false; tabIcons[i] = icon;
        }
        for (int i = 0; i < 8; i++)
        {
            int index = i;
            var box = PortraitLayout.Action(i);
            actions[i] = Button("", root.transform, box.X, box.Y, box.Width, box.Height, () =>
            {
                if (index < owner.View.Actions.Count) owner.Handle(owner.View.Actions[index].Command);
            }, out actionText[i]);
        }
        keys = new GameObject("Keyboard", typeof(RectTransform)); keys.transform.SetParent(root.transform, false);
        Place(keys.GetComponent<RectTransform>(), 18, 154, 444, 228);
        const string letters = "1234567890QWERTYUIOPASDFGHJKL;ZXCVBNM,.-/_:# +?=";
        for (int i = 0; i < letters.Length; i++)
        {
            string key = letters[i].ToString();
            var keyButton = Button(key == " " ? "SP" : key, keys.transform, i % 10 * 44, i / 10 * 44, 38, 38, () => owner.Type(key), out Text keyLabel);
            keyLabel.fontSize = 16; keyboard.Add(keyButton);
        }
        keyboard.Add(Button("Back", keys.transform, 8 * 44, 4 * 44, 82, 38, () => owner.Handle("backspace"), out _));
        contactPointer = Image("Finger Contact", root.transform, 0, 0, 16, 16);
        contactPointer.rectTransform.pivot = new Vector2(.5f, .5f);
        var contactOutline = contactPointer.gameObject.AddComponent<Outline>();
        contactOutline.effectColor = Color.black; contactOutline.effectDistance = new Vector2(2, -2);
        var contactCanvas = contactPointer.gameObject.AddComponent<Canvas>();
        contactCanvas.overrideSorting = true; contactCanvas.sortingOrder = canvas.sortingOrder + 1;
        Shader overlay = Shader.Find("GUI/Text Shader");
        if (overlay != null && overlay.isSupported)
        {
            contactMaterial = new Material(overlay) { renderQueue = 4000 };
            contactPointer.material = contactMaterial;
        }
        contactPointer.gameObject.SetActive(false);
        pointer = new GameObject("ChudPad Finger Pointer", typeof(MeshFilter), typeof(MeshRenderer));
        pointer.GetComponent<MeshFilter>().sharedMesh = PointerMesh.Sphere;
        pointer.name = "ChudPad Finger Pointer"; pointer.layer = 2;
        Object.DontDestroyOnLoad(pointer);
        Shader shader = Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        pointerMaterial = new Material(shader); pointer.GetComponent<Renderer>().sharedMaterial = pointerMaterial;
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
        notice = new GameObject("ChudPad Notice", typeof(RectTransform), typeof(Canvas));
        Object.DontDestroyOnLoad(notice);
        notice.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace; notice.GetComponent<Canvas>().sortingOrder = 35;
        notice.GetComponent<RectTransform>().sizeDelta = new Vector2(680, 110); notice.transform.localScale = Vector3.one * .0005f;
        noticeBackground = Image("Background", notice.transform, 0, 0, 680, 110);
        noticeText = Text("Notice", notice.transform, 16, 12, 648, 88, 22);
        foreach (Transform child in notice.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
        notice.SetActive(false);
        Recolor();
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
    }
    private Image Image(string name, Transform parent, float x, float y, float width, float height)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false); Place(image.rectTransform, x, y, width, height); image.raycastTarget = false;
        image.sprite = cornerSprite; image.type = UnityEngine.UI.Image.Type.Sliced;
        return image;
    }
    private Text Text(string name, Transform parent, float x, float y, float width, float height, int size)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false); Place(text.rectTransform, x, y, width, height);
        text.font = font; text.fontSize = size; text.supportRichText = false; text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }
    private PadTouch Button(string label, Transform parent, float x, float y, float width, float height, Action click, out Text text)
    {
        var image = Image(label, parent, x, y, width, height);
        image.gameObject.layer = 5;
        var button = image.gameObject.AddComponent<PadTouch>(); button.Press = click; button.Image = image;
        text = Text("Label", image.transform, 8, 3, width - 16, height - 6, 20); text.text = label; text.alignment = TextAnchor.MiddleCenter;
        return button;
    }
    internal static Color Parse(string color) { ColorUtility.TryParseHtmlString(color, out Color result); return result; }
    internal void Recolor()
    {
        if (!IsAlive) return;
        var theme = owner.Theme;
        background.color = Parse(theme.Background); sidebar.color = Parse(theme.Panel); sidebarBorder.color = Parse(theme.GradientEnd);
        panelEdge.color = Parse(theme.GradientEnd); panelShadow.color = new Color(0, 0, 0, .3f); activeMarker.color = Parse(theme.Accent);
        var cardColor = Parse(theme.Panel); cardColor.a = .65f; contentCard.color = cardColor;
        if (gradient != null) Object.Destroy(gradient);
        gradient = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < 64; i++) gradient.SetPixel(0, i, Color.Lerp(Parse(theme.Panel), Parse(theme.GradientEnd), i / 63f));
        gradient.Apply();
        header.texture = gradient; header.color = Color.white;
        foreach (Text text in root.GetComponentsInChildren<Text>(true)) text.color = Parse(theme.Text);
        footer.color = Parse(theme.Muted);
        noticeText.color = Parse(theme.Text); noticeBackground.color = Parse(theme.Panel);
        foreach (PadTouch touch in nav.Concat(actions).Concat(keyboard).Concat(contentButtons))
        {
            touch.Normal = Parse(theme.Panel); touch.Active = Parse(theme.Pressed);
            if (touch.Image != null) touch.Image.color = touch.Normal;
        }
        foreach (var tab in nav) tab.Normal = Parse(theme.Background);
        if (pointerMaterial != null) pointerMaterial.color = Parse(theme.Accent);
        contactPointer.color = Parse(theme.Accent);
    }

    internal void RefreshPanel(PadView view)
    {
        if (!IsAlive) return;
        title.text = "ChudPad";
        footer.text = owner.HasNotice ? view.Footer : "v" + Plugin.Build;
        var selectedTab = PortraitLayout.Nav((int)owner.Page);
        Place(activeMarker.rectTransform, 3, selectedTab.Y - PortraitLayout.Sidebar.Y + 9, 3, 30);
        body.fontSize = owner.Page == PadPage.Checker || view.Preview != null ? 18 : 20;
        if (contentKey != view.Key) { contentKey = view.Key; bodyScroll = 0; }
        body.text = view.Text; editor.text = owner.Draft;
        bool editing = owner.Edit.Length > 0;
        keys.SetActive(editing); editor.gameObject.SetActive(editing); body.gameObject.SetActive(!editing);
        for (int i = 0; i < nav.Length; i++)
        {
            bool selected = i == (int)owner.Page;
            nav[i].Image!.color = nav[i] == pressed && Time.unscaledTime < releaseAt ? nav[i].Active : selected ? Parse(owner.Theme.GradientEnd) : nav[i].Normal;
            tabIcons[i].color = Parse(selected ? owner.Theme.Accent : owner.Theme.Text);
        }
        for (int i = 0; i < actions.Length; i++)
        {
            bool exists = i < view.Actions.Count;
            actions[i].gameObject.SetActive(exists);
            if (!exists) continue;
            actionText[i].text = view.Actions[i].Label;
            actions[i].Usable = view.Actions[i].Enabled;
            var color = actions[i] == pressed && Time.unscaledTime < releaseAt ? actions[i].Active : actions[i].Normal; color.a = actions[i].Usable ? 1 : .35f; actions[i].Image!.color = color;
        }
        preview.gameObject.SetActive(view.Preview != null && !editing); preview.texture = view.Preview;
        bool hasPreview = view.Preview != null && !editing;
        bodyVisibleHeight = editing ? 64 : hasPreview ? 110 : Mathf.Clamp(body.preferredHeight + 8, 70, PortraitLayout.Content.Height);
        bodyViewport.sizeDelta = new Vector2(PortraitLayout.Content.Width, bodyVisibleHeight);
        contentCard.rectTransform.sizeDelta = new Vector2(PortraitLayout.Content.Width + 12, bodyVisibleHeight + 12);
        float height = Mathf.Max(bodyVisibleHeight, body.preferredHeight + 8);
        body.rectTransform.sizeDelta = new Vector2(PortraitLayout.Content.Width, height);
        bodyLimit = Mathf.Max(0, height - bodyVisibleHeight);
        if (editing) bodyScroll = 0;
        bool scrolling = !editing && bodyLimit > 1;
        float extent = editing ? 308 : hasPreview ? 266 : bodyVisibleHeight;
        panelHeight = PortraitLayout.PanelHeight(PortraitLayout.Rows(view.Actions.Count, view.ListActions), extent, scrolling);
        if (!owner.DesktopMode) panelHeight = PortraitLayout.Height;
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(PortraitLayout.Width, panelHeight);
        background.rectTransform.sizeDelta = new Vector2(PortraitLayout.Width, panelHeight);
        panelEdge.rectTransform.sizeDelta = new Vector2(PortraitLayout.Width + 4, panelHeight + 4);
        panelShadow.rectTransform.sizeDelta = new Vector2(PortraitLayout.Width, panelHeight);
        Place(footer.rectTransform, 18, panelHeight - 42, 444, 30);
        for (int i = 0; i < actions.Length; i++)
        {
            var box = PortraitLayout.CompactAction(i, view.ListActions, extent, scrolling);
            Place((RectTransform)actions[i].transform, box.X, box.Y, box.Width, box.Height);
            Place(actionText[i].rectTransform, 8, 3, box.Width - 16, box.Height - 6);
            actionText[i].fontSize = box.Width < 300 ? 17 : 19;
        }
        float scrollY = PortraitLayout.Content.Y + extent + 2;
        Place((RectTransform)contentButtons[1].transform, 18, scrollY, 74, 24);
        Place((RectTransform)contentButtons[2].transform, 388, scrollY, 74, 24);
        Place(scrollStatus.rectTransform, 102, scrollY, 276, 24);
        ScrollContent(0);
        contentButtons[1].gameObject.SetActive(scrolling); contentButtons[2].gameObject.SetActive(scrolling); scrollStatus.gameObject.SetActive(scrolling);
        if (hasPreview && view.Preview != null && view.Preview.width > 0 && view.Preview.height > 0)
        {
            float aspect = view.Preview.width / (float)view.Preview.height;
            float previewWidth = Mathf.Min(260, 146 * aspect), previewHeight = Mathf.Min(146, 260 / aspect);
            Place(preview.rectTransform, (PortraitLayout.Width - previewWidth) / 2, 200 + (146 - previewHeight) / 2, previewWidth, previewHeight);
        }
    }

    private void ScrollContent(float amount)
    {
        bodyScroll = Mathf.Clamp(bodyScroll + amount, 0, bodyLimit);
        body.rectTransform.anchoredPosition = new Vector2(0, bodyScroll);
        contentButtons[1].Usable = bodyScroll > 0; contentButtons[2].Usable = bodyScroll < bodyLimit;
        scrollStatus.text = bodyLimit > 1 ? Mathf.RoundToInt(bodyScroll / bodyLimit * 100) + "%" : "";
    }

    internal void Tick(bool visible)
    {
        PointerOverPanel = false;
        if (!IsAlive) return;
        var tagger = GorillaTagger.Instance;
        Transform? head = tagger != null && tagger.headCollider != null ? tagger.headCollider.transform : null;
        Transform? left = tagger != null ? tagger.leftHandTransform : null;
        Transform? right = tagger != null ? tagger.rightHandTransform : null;
        bool showNotice = head != null && owner.Ready && owner.Settings.AnnounceClients && !owner.Visible && owner.HasNotice;
        if (notice.activeSelf != showNotice) notice.SetActive(showNotice);
        if (showNotice && head != null)
        {
            notice.transform.SetPositionAndRotation(head.TransformPoint(new Vector3(0, -.19f, .65f)), head.rotation);
            noticeText.text = PadSettings.Trim(owner.Notice, 150);
        }
        visible = visible && tagger != null && head != null && left != null && right != null;
        bool opened = visible && !root.activeSelf;
        if (root.activeSelf != visible) root.SetActive(visible);
        bool showPointer = visible && !owner.DesktopMode;
        if (pointer.activeSelf != showPointer) pointer.SetActive(showPointer);
        if (!showPointer && contactPointer.gameObject.activeSelf) contactPointer.gameObject.SetActive(false);
        if (!visible || tagger == null || head == null || left == null || right == null) { pinned = false; palmHand = null; fingerPress.Reset(); return; }
        if (pressed != null && Time.unscaledTime >= releaseAt) { if (pressed.Image != null) pressed.Image.color = pressed.Normal; pressed = null; RefreshPanel(owner.View); }
        if (!owner.DesktopMode) { FingerControls(head, left, right, opened); return; }
        Ray aimRay;
        bool select;
        if (owner.DesktopMode)
        {
            desktopCamera = DesktopCameraLib.Get();
            if (desktopCamera == null || Mouse.current == null) { root.SetActive(false); pointer.SetActive(false); return; }
            float halfHeight = desktopCamera.orthographic ? desktopCamera.orthographicSize : DesktopPlacement.Distance * Mathf.Tan(desktopCamera.fieldOfView * .5f * Mathf.Deg2Rad);
            bool beside = AstraCompanions.DesktopPanels.Visible("ChudOS");
            float fit = DesktopPlacement.Scale(halfHeight, desktopCamera.aspect, panelHeight, beside);
            float x = beside ? DesktopPlacement.CenterX(halfHeight, desktopCamera.aspect, fit) : DesktopPlacement.X;
            if (!Mathf.Approximately(root.transform.localScale.x, fit)) root.transform.localScale = Vector3.one * fit;
            desktopPose = true;
            root.transform.SetPositionAndRotation(desktopCamera.transform.TransformPoint(new Vector3(x, DesktopPlacement.Y, DesktopPlacement.Distance)), desktopCamera.transform.rotation);
            aimRay = desktopCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            var mouse = Mouse.current.position.ReadValue();
            select = !Companions.PadBridge.DesktopCaptured && !AstraCompanions.DesktopPointer.Blocked(50, new Vector2(mouse.x, Screen.height - mouse.y)) && Application.isFocused && Mouse.current.leftButton.wasPressedThisFrame;
        }
        else return;
        Vector3 origin = aimRay.origin, direction = aimRay.direction;
        var plane = new Plane(root.transform.forward, root.transform.position);
        bool hit = plane.Raycast(aimRay, out float distance) && distance is > 0 and < 3f;
        Vector3 point = hit ? aimRay.GetPoint(distance) : origin + direction * 1.5f;
        if (hit)
        {
            Vector3 local = root.transform.InverseTransformPoint(point);
            var rect = root.GetComponent<RectTransform>().rect;
            var rail = PortraitLayout.Sidebar;
            float x = local.x - rect.xMin, y = rect.yMax - local.y;
            PointerOverPanel = rect.Contains(new Vector2(local.x, local.y)) || new Rect(rail.X - 2, rail.Y - 2, rail.Width + 4, rail.Height + 4).Contains(new Vector2(x, y));
        }
        if (hit && owner.DesktopMode && owner.Edit.Length == 0 && Mouse.current != null)
        {
            Vector3 local = bodyViewport.InverseTransformPoint(point);
            if (bodyViewport.rect.Contains(new Vector2(local.x, local.y)))
            {
                float wheel = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > .01f) ScrollContent(-wheel * .6f);
            }
        }
        if (!select || !hit || Time.unscaledTime < nextClick) return;
        PadTouch? button = Pick(point);
        if (button != null)
        {
            nextClick = Time.unscaledTime + .18f;
            button.Press?.Invoke();
            pressed = button; button.Image!.color = button.Active; releaseAt = Time.unscaledTime + .16f;
        }
    }
    private void FingerControls(Transform head, Transform left, Transform right, bool opened)
    {
        Transform hand = owner.Settings.Hand == PadHand.Left ? left : right;
        Transform finger = owner.Settings.Hand == PadHand.Left ? right : left;
        if (opened || desktopPose || palmHand != hand)
        {
            Vector3 awayFromHead = hand.position - head.position;
            Vector3 facing = awayFromHead.sqrMagnitude > .0001f ? awayFromHead.normalized : head.forward;
            Vector3 up = Vector3.ProjectOnPlane(head.up, facing);
            if (up.sqrMagnitude < .0001f) up = Vector3.ProjectOnPlane(head.forward, facing);
            Quaternion aligned = Quaternion.LookRotation(facing, up.normalized);
            palmBase = Quaternion.Inverse(hand.rotation) * aligned;
            palmHand = hand; pinned = false; desktopPose = false; fingerPress.Reset();
        }
        float scale = HandScale(hand);
        var placement = owner.Settings.CurrentPlacement();
        palmRotation = palmBase * Quaternion.Euler(PalmSettings.Angle(placement.Pitch), PalmSettings.Angle(placement.Yaw), PalmSettings.Angle(placement.Roll));
        float side = PalmPlacement.OffsetX(owner.Settings.Hand, placement.Size, placement.Side);
        palmOffset = new Vector3(0, .02f, 0) + palmBase * new Vector3(side, placement.Height, -.072f - placement.Distance);
        if (!owner.Settings.PinToWorld || !pinned)
        {
            root.transform.localScale = Vector3.one * (PalmPlacement.Scale * scale * placement.Size);
            root.transform.SetPositionAndRotation(hand.TransformPoint(palmOffset), hand.rotation * palmRotation);
            pinned = owner.Settings.PinToWorld;
        }
        float fingerScale = HandScale(finger);
        pointer.transform.position = finger.TransformPoint(new Vector3(0, -.1f, 0));
        pointer.transform.localScale = Vector3.one * (.012f * fingerScale);
        var plane = new Plane(root.transform.forward, root.transform.position);
        float depth = Mathf.Abs(plane.GetDistanceToPoint(pointer.transform.position));
        var point = plane.ClosestPointOnPlane(pointer.transform.position);
        var local = root.transform.InverseTransformPoint(point); var rect = root.GetComponent<RectTransform>().rect;
        var rail = PortraitLayout.Sidebar;
        bool inside = rect.Contains(local) || new Rect(rail.X - 2, rail.Y - 2, rail.Width + 4, rail.Height + 4).Contains(new Vector2(local.x - rect.xMin, rect.yMax - local.y));
        PointerOverPanel = depth <= .025f * fingerScale && inside;
        bool showContact = PalmPlacement.ShowContact(depth, fingerScale, inside);
        if (contactPointer.gameObject.activeSelf != showContact) contactPointer.gameObject.SetActive(showContact);
        if (showContact)
        {
            contactPointer.rectTransform.sizeDelta = Vector2.one * (.012f * fingerScale / Mathf.Max(Mathf.Abs(root.transform.lossyScale.x), .000001f));
            float front = plane.GetDistanceToPoint(head.position) < 0 ? -1 : 1;
            contactPointer.transform.position = point + root.transform.forward * (front * .002f * fingerScale);
        }
        var button = depth <= .01f * fingerScale ? Pick(point) : null;
        if (!fingerPress.Tick(button != null ? button.GetInstanceID() : 0) || button == null || Time.unscaledTime < nextClick) return;
        nextClick = Time.unscaledTime + .2f;
        button.Press?.Invoke(); pressed = button; button.Image!.color = button.Active; releaseAt = Time.unscaledTime + .2f;
    }
    private static float HandScale(Transform hand)
    {
        float scale = Mathf.Abs(hand.lossyScale.x);
        return float.IsNaN(scale) || float.IsInfinity(scale) ? 1 : Mathf.Clamp(scale, .1f, 10);
    }
    internal void ApplyPlacement(bool align = false) { pinned = false; fingerPress.Reset(); if (align) palmHand = null; }
    private PadTouch? Pick(Vector3 point)
    {
        PadTouch? Find(IEnumerable<PadTouch> buttons)
        {
            foreach (PadTouch touch in buttons)
            {
                if (!touch.gameObject.activeInHierarchy || !touch.Usable) continue;
                var rect = (RectTransform)touch.transform;
                Vector3 local = rect.InverseTransformPoint(point);
                if (rect.rect.Contains(new Vector2(local.x, local.y))) return touch;
            }
            return null;
        }
        return Find(nav) ?? Find(actions) ?? Find(contentButtons) ?? (keys.activeSelf ? Find(keyboard) : null);
    }
    internal bool DesktopPress(Ray ray)
    {
        if (!Displayed || !Application.isFocused || Time.unscaledTime < nextClick) return false;
        var plane = new Plane(root.transform.forward, root.transform.position);
        if (!plane.Raycast(ray, out float distance) || distance <= 0 || distance > 5) return false;
        var button = Pick(ray.GetPoint(distance));
        if (button == null) return false;
        nextClick = Time.unscaledTime + .18f;
        button.Press?.Invoke(); pressed = button;
        button.Image!.color = button.Active; releaseAt = Time.unscaledTime + .16f;
        return true;
    }
    internal bool ContainsScreenPoint(Vector2 point)
    {
        if (!Displayed || !owner.DesktopMode) return false;
        var camera = DesktopCameraLib.Get(); if (camera == null) return false;
        var ray = camera.ScreenPointToRay(new Vector2(point.x, Screen.height - point.y));
        var plane = new Plane(root.transform.forward, root.transform.position);
        if (!plane.Raycast(ray, out float distance) || distance <= 0 || distance > 5) return false;
        var local = root.transform.InverseTransformPoint(ray.GetPoint(distance)); var rect = root.GetComponent<RectTransform>().rect;
        var rail = PortraitLayout.Sidebar;
        return rect.Contains(local) || new Rect(rail.X - 2, rail.Y - 2, rail.Width + 4, rail.Height + 4).Contains(new Vector2(local.x - rect.xMin, rect.yMax - local.y));
    }
    public void Dispose()
    {
        Object.Destroy(root); Object.Destroy(pointer); Object.Destroy(notice);
        if (pointerMaterial != null) Object.Destroy(pointerMaterial);
        if (contactMaterial != null) Object.Destroy(contactMaterial);
        if (gradient != null) Object.Destroy(gradient);
        Object.Destroy(cornerSprite); Object.Destroy(cornerTexture);
    }
}
