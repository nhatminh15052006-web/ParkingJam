using UnityEngine;

public sealed partial class ParkingJam
{
    private const int TutorialFrameCount = 72;
    private const int TutorialFps = 12;
    private bool showLevelTutorial;
    private double tutorialStartTime;
    private Texture2D tutorialPoster;
    private Texture2D tutorialFrames0, tutorialFrames1;
    private GUIStyle tutorialCaptionStyle;

    private void OpenLevelTutorial()
    {
        if (!Application.isPlaying || level == null || level.levelId != 1)
            return;

        tutorialPoster = Resources.Load<Texture2D>("ParkingJam/Level1TutorialPoster");
        tutorialFrames0 = Resources.Load<Texture2D>("ParkingJam/Level1TutorialFrames0");
        tutorialFrames1 = Resources.Load<Texture2D>("ParkingJam/Level1TutorialFrames1");
        showLevelTutorial = true;
        ReplayLevelTutorial();
    }

    private void ReplayLevelTutorial()
    {
        tutorialStartTime = Time.unscaledTimeAsDouble;
    }

    private void CloseLevelTutorial()
    {
        showLevelTutorial = false;
        tutorialFrames0 = tutorialFrames1 = tutorialPoster = null;
    }

    private bool DrawTutorialFrame(Rect video, float elapsed)
    {
        if (tutorialPoster != null)
            uiLayer.Image(UiPixelRect(video), tutorialPoster, Color.white);

        // Each sheet holds five columns by eight rows of the moving part of the board.
        int frame = Mathf.Clamp(Mathf.FloorToInt(elapsed * TutorialFps), 0, TutorialFrameCount - 1);
        const int columns = 5, framesPerSheet = 40;
        Texture2D sheet = frame < framesPerSheet ? tutorialFrames0 : tutorialFrames1;
        if (sheet == null) return false;

        int tile = frame % framesPerSheet;
        const int tileWidth = 385, tileHeight = 199, padding = 2;
        const int width = tileWidth - 2 * padding, height = tileHeight - 2 * padding;
        const float sheetWidth = columns * tileWidth;
        const float sheetHeight = (framesPerSheet / columns) * tileHeight;
        float left = tile % columns * tileWidth + padding;
        float top = tile / columns * tileHeight + padding;
        // Rows in the PNG start at the top, while Image.uv starts at the bottom.
        Rect uv = new Rect(left / sheetWidth, 1f - (top + height) / sheetHeight,
            width / sheetWidth, height / sheetHeight);

        // In the original 480-point board, this is the rectangle containing the car, hand and exit.
        Rect motion = new Rect(video.x + video.width * (69f / 480f), video.y + video.height * (156f / 480f),
            video.width * (width / 480f), video.height * (height / 480f));
        uiLayer.Image(UiPixelRect(motion), sheet, Color.white, uv: uv);
        return true;
    }

    private struct LevelTutorialLayout
    {
        public Rect panel, video, title, caption, replay, play;
    }

    private static LevelTutorialLayout GetLevelTutorialLayout()
    {
        Rect safe = SafeUiFrame();
        var layout = new LevelTutorialLayout();
        bool wide = safe.width >= 900f && safe.width > safe.height;
        float width = Mathf.Min(safe.width - 40f, wide ? 980f : 658f);
        const float pad = 20f;
        float side = wide ? Mathf.Min(safe.height - 72f, width * 0.51f)
            : Mathf.Min(width - 2f * pad, safe.height - 282f);
        float height = wide ? side + 2f * pad : side + 248f;
        Rect panel = new Rect(safe.center - new Vector2(width, height) * 0.5f, new Vector2(width, height));
        layout.panel = panel;
        layout.video = new Rect(wide ? panel.x + pad : panel.center.x - side * 0.5f,
            panel.y + (wide ? pad : 72f), side, side);
        float left = wide ? layout.video.xMax + pad : panel.x + pad;
        float right = panel.xMax - pad;
        layout.title = new Rect(left, wide ? panel.center.y - 146f : panel.y + 8f, right - left, 60f);
        layout.caption = new Rect(left, wide ? layout.title.yMax + 12f : layout.video.yMax + 8f,
            right - left, wide ? 100f : 70f);
        const float gap = 12f, buttonHeight = 68f;
        float y = wide ? layout.caption.yMax + 20f : panel.yMax - pad - buttonHeight;
        float replayWidth = (right - left - gap) * 0.38f;
        layout.replay = new Rect(left, y, replayWidth, buttonHeight);
        layout.play = new Rect(layout.replay.xMax + gap, y, right - layout.replay.xMax - gap, buttonHeight);
        return layout;
    }

    private string GetLevelTutorialAction(Vector2 guiPoint)
    {
        LevelTutorialLayout layout = GetLevelTutorialLayout();
        if (layout.play.Contains(guiPoint)) return "tutorial:close";
        if (layout.replay.Contains(guiPoint)) return "tutorial:replay";
        return UiBackground;
    }

    private void DrawLevelTutorial()
    {
        LevelTutorialLayout layout = GetLevelTutorialLayout();
        DrawUiPanel(new Rect(0f, 0f, Screen.width / uiScale, Screen.height / uiScale),
            new Color32(24, 49, 53, 175), 0f);
        DrawToyPlate(layout.panel, UiSurface, ShopWood, 32f, 6f);
        DrawUiLabel(layout.title, "Đưa xe đỏ ra ngoài", winTitleStyle);
        DrawUiPanel(layout.video, UiMint, 4f);
        float elapsed = (float)(Time.unscaledTimeAsDouble - tutorialStartTime);
        bool hasAnimation = DrawTutorialFrame(layout.video, elapsed);

        string caption;
        if (!hasAnimation)
            caption = "Chạm xe đỏ, kéo sang phải đến mũi tên rồi thả tay.";
        else if (elapsed >= 4.5f)
            caption = "Đến cửa thoát, thả tay để qua màn.";
        else if (elapsed >= 1.5f)
            caption = "Giữ tay và kéo xe sang phải, về phía mũi tên.";
        else
            caption = "Chạm và giữ ngón tay trên xe đỏ.";

        if (tutorialCaptionStyle == null)
            tutorialCaptionStyle = CreateUiTextStyle(27, UiInk, TextAnchor.MiddleCenter, wrap: true);
        DrawUiLabel(layout.caption, caption, tutorialCaptionStyle);
        DrawUiBox(ButtonFeedbackRect(layout.replay, "tutorial:replay"), "Xem lại", buttonStyle, interactive: true);
        DrawUiBox(ButtonFeedbackRect(layout.play, "tutorial:close"), "Bắt đầu chơi", selectedButtonStyle, interactive: true);
    }
}
