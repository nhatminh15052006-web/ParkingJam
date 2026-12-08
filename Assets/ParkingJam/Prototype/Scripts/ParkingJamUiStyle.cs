using UnityEngine;

public sealed partial class ParkingJam
{
    private static readonly Color UiInk = new Color32(38, 59, 63, 255);
    private static readonly Color UiMuted = new Color32(66, 84, 80, 255);
    private static readonly Color UiSurface = new Color32(255, 249, 227, 255);
    private static readonly Color UiAccent = new Color32(21, 105, 101, 255);
    private static readonly Color UiMint = new Color32(222, 247, 238, 255);
    private static readonly Color UiGold = new Color32(255, 241, 206, 255);

    private ParkingJamUiLayer uiLayer;
    private float uiScale;
    private Font uiFont;
    private Vector2 uiPointer;
    private Vector2Int uiScreenSize;
    private Texture2D menuBackdrop;
    private Texture2D menuLogo;
    private GUIStyle winTitleStyle;
    private GUIStyle winBodyStyle;
    private GUIStyle winStatusStyle;
    private bool uiStylesReady;

    private void EnsureStyles()
    {
        if (uiStylesReady)
        {
            return;
        }

        uiFont = Resources.Load<Font>("ParkingJam/UI/Inter-Regular");
        menuLogo = Resources.Load<Texture2D>("ParkingJam/UI/ParkingJamLogo");
        menuBackdrop = Resources.Load<Texture2D>("ParkingJam/UI/ToyTownBackdrop");
        titleStyle = CreateUiTextStyle(37, UiInk);
        subtitleStyle = CreateUiTextStyle(23, UiInk);
        smallStyle = CreateUiTextStyle(20, UiInk, wrap: true);
        metricValueStyle = CreateUiTextStyle(30, UiInk);

        buttonStyle = CreateUiTextStyle(22, UiAccent, TextAnchor.MiddleCenter);
        selectedButtonStyle = CreateUiTextStyle(22, Color.white, TextAnchor.MiddleCenter);
        lockedButtonStyle = CreateUiTextStyle(20, UiMuted, TextAnchor.MiddleCenter);

        menuCardTitleStyle = CreateUiTextStyle(30, UiInk, TextAnchor.MiddleCenter);
        menuInstructionStyle = CreateUiTextStyle(21, UiAccent, TextAnchor.MiddleCenter,
            wrap: true);

        winTitleStyle = CreateUiTextStyle(36, UiInk, TextAnchor.MiddleCenter);
        winBodyStyle = CreateUiTextStyle(23, UiInk, TextAnchor.MiddleCenter);
        winStatusStyle = CreateUiTextStyle(20, UiMuted, TextAnchor.MiddleCenter,
            weight: FontStyle.Normal, wrap: true);
        uiStylesReady = true;
    }

    private GUIStyle CreateUiTextStyle(int size, Color color,
        TextAnchor alignment = TextAnchor.MiddleLeft, FontStyle weight = FontStyle.Bold,
        bool wrap = false)
    {
        GUIStyle style = new GUIStyle
        {
            font = uiFont,
            fontSize = size,
            fontStyle = weight,
            alignment = alignment,
            clipping = TextClipping.Clip,
            wordWrap = wrap
        };
        SetStateTextColor(style, color);
        return style;
    }

    private static void SetStateTextColor(GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;
        style.onNormal.textColor = color;
        style.onHover.textColor = color;
        style.onActive.textColor = color;
        style.onFocused.textColor = color;
    }

    private Rect UiPixelRect(Rect rect)
    {
        return Rect.MinMaxRect(
            Mathf.Round(rect.xMin * uiScale), Mathf.Round(rect.yMin * uiScale),
            Mathf.Round(rect.xMax * uiScale), Mathf.Round(rect.yMax * uiScale));
    }

    private void DrawUiLabel(Rect rect, string label, GUIStyle style)
    {
        uiLayer.Text(UiPixelRect(rect), label, style.fontSize * uiScale,
            style.normal.textColor, style.fontStyle, style.alignment, style.wordWrap);
    }

    private void DrawUiPanel(Rect rect, Color fill, float radius = 18f, bool shadow = false)
    {
        Rect pixels = UiPixelRect(rect);
        float pixelRadius = radius * uiScale;
        if (shadow)
        {
            Rect shade = pixels;
            shade.y += Mathf.Max(1f, Mathf.Round(4f * uiScale));
            uiLayer.Box(shade, new Color32(45, 66, 56, 35), pixelRadius);
        }

        uiLayer.Box(pixels, fill, pixelRadius);
    }

    private void DrawToyPlate(Rect rect, Color face, Color edge, float radius = 18f, float depth = 4f)
    {
        DrawUiPanel(rect, edge, radius, shadow: true);
        Rect lip = new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - depth - 1f);
        DrawUiPanel(lip, Color.Lerp(face, Color.white, 0.46f), radius - 1f);
        lip.yMin += 2f;
        DrawUiPanel(lip, face, radius - 2f);
    }

    private void DrawToyIcon(Rect rect, ToyIcon icon)
    {
        uiLayer.Icon(UiPixelRect(rect), icon);
    }

    private void DrawUiBox(Rect rect, string label, GUIStyle style, bool interactive = false)
    {
        bool primary = style == selectedButtonStyle;
        bool locked = style == lockedButtonStyle;
        Color face = locked ? new Color32(221, 229, 212, 255) : primary ? UiAccent : UiMint;
        Color edge = locked ? new Color32(158, 173, 152, 255)
            : primary ? new Color32(19, 77, 79, 255) : new Color32(113, 173, 158, 255);
        if (interactive && UiPixelRect(rect).Contains(uiPointer))
            face = Color.Lerp(face, Color.white, primary ? 0.035f : 0.16f);
        DrawToyPlate(rect, face, edge, 17f, 4f);
        if (!string.IsNullOrEmpty(label))
            DrawUiLabel(rect, label, style);
    }

    private void DrawMenuBackdrop(float viewWidth, float viewHeight)
    {
        Rect screen = new Rect(0f, 0f, viewWidth, viewHeight);
        if (menuBackdrop != null)
            uiLayer.Backdrop(UiPixelRect(screen), menuBackdrop);
        else
            DrawUiPanel(screen, UiMint, 0f);
    }
}
