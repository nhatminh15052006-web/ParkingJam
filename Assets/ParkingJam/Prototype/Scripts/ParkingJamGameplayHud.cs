using UnityEngine;

public sealed partial class ParkingJam
{
    private static readonly Color DashboardEdge = new Color32(106, 153, 137, 255);
    private static readonly Color DashboardMint = new Color32(218, 241, 225, 255);
    private static readonly Color DashboardHoney = new Color32(255, 222, 142, 255);
    private static readonly Color DashboardCoral = new Color32(255, 199, 163, 255);

    private GUIStyle playLevelStyle, playValueStyle, playLabelStyle, playCountStyle;
    private GUIStyle playToolStyle, compactToolStyle, ratingLabelStyle;

    private struct GameplayLayout
    {
        public Rect board, header, title, coins, hints, moves, best;
        public Rect dock, back, settings, restart, hintAction;
    }

    private GameplayLayout GetGameplayLayout(float viewWidth, float viewHeight)
    {
        Rect safe = SafeUiFrame();
        bool wide = safe.width >= safe.height * 1.42f;
        bool restart = IsActionVisible("restart");
        bool hint = IsActionVisible("hint");
        float column = wide ? Mathf.Clamp(safe.width * 0.39f, 374f, 522f) : Mathf.Min(safe.width - 28f, 832f);
        float panelWidth = Mathf.Min(column, 704f);
        const float headerHeight = 170f;
        const float dockHeight = 110f;
        float center, headerY, dockY;
        var result = new GameplayLayout();

        if (wide)
        {
            float boardAspect = level == null ? 1f : (level.width + 2.6f) / (level.height + 2.6f);
            float boardWidth = Mathf.Min(safe.height * boardAspect - 24f, safe.width - column - 48f);
            float left = safe.center.x - (column + 20f + boardWidth) * 0.5f;
            center = left + column * 0.5f;
            headerY = safe.center.y - 0.5f * (headerHeight + 24f + dockHeight);
            dockY = headerY + headerHeight + 24f;
            result.board = new Rect(left + column + 20f, safe.y + 12f, boardWidth, safe.height - 24f);
        }
        else
        {
            center = safe.center.x;
            float edgeY = Mathf.Clamp((safe.height - safe.width - headerHeight - dockHeight) * 0.26f, 12f, 72f);
            headerY = safe.yMin + edgeY;
            dockY = safe.yMax - edgeY - dockHeight;
            result.board = Rect.MinMaxRect(safe.xMin + 5f, headerY + headerHeight + 12f,
                safe.xMax - 5f, dockY - 12f);
        }

        result.header = new Rect(center - panelWidth * 0.5f, headerY, panelWidth, headerHeight);
        const float pad = 12f;
        float half = (panelWidth - 3f * pad) * 0.5f;
        float titleWidth = Mathf.Clamp(panelWidth * 0.35f, 124f, 228f);
        result.title = new Rect(center - titleWidth * 0.5f, headerY - 4f, titleWidth, 68f);
        float balanceWidth = Mathf.Min(186f, (panelWidth - titleWidth) * 0.5f - pad - 4f);
        result.coins = new Rect(result.header.x + pad, headerY + 9f, balanceWidth, 46f);
        result.hints = new Rect(result.header.xMax - pad - balanceWidth, result.coins.y, balanceWidth, 46f);
        result.moves = new Rect(result.header.x + pad, headerY + 71f, half, headerHeight - 83f);
        result.best = new Rect(result.moves.xMax + pad, result.moves.y, half, result.moves.height);

        // Early levels keep only navigation; the dock grows as each tool unlocks.
        float nav = 76f;
        float gap = 8f;
        float tool = Mathf.Min(156f, (column - 2f * pad - 2f * nav - 3f * gap) * 0.5f);
        float dockWidth = 2f * pad + 2f * nav + gap + (restart ? gap + tool : 0f) + (hint ? gap + tool : 0f);
        result.dock = new Rect(center - dockWidth * 0.5f, dockY, dockWidth, dockHeight);
        float y = dockY + (dockHeight - nav) * 0.5f;
        result.back = new Rect(result.dock.x + pad, y, nav, nav);
        float next = result.back.xMax + gap;
        if (restart)
        {
            result.restart = new Rect(next, dockY + 8f, tool, dockHeight - 16f);
            next = result.restart.xMax + gap;
        }
        if (hint)
        {
            result.hintAction = new Rect(next, dockY + 8f, tool, dockHeight - 16f);
            next = result.hintAction.xMax + gap;
        }
        result.settings = new Rect(next, y, nav, nav);
        return result;
    }

    private void DrawGameplayHud(GameplayLayout layout)
    {
        if (playLevelStyle == null)
        {
            playLevelStyle = CreateUiTextStyle(32, UiInk, TextAnchor.MiddleCenter);
            playValueStyle = CreateUiTextStyle(34, UiInk);
            playLabelStyle = CreateUiTextStyle(25, UiInk);
            playCountStyle = CreateUiTextStyle(27, UiInk);
            playToolStyle = CreateUiTextStyle(26, UiInk, TextAnchor.MiddleCenter);
            compactToolStyle = CreateUiTextStyle(22, UiInk, TextAnchor.MiddleCenter);
            ratingLabelStyle = CreateUiTextStyle(25, UiInk, TextAnchor.MiddleCenter);
        }

        DrawToyPlate(layout.header, UiSurface, DashboardEdge, 32f, 6f);
        DrawToyPlate(layout.title, DashboardHoney, new Color32(195, 140, 69, 255), 31f, 5f);
        DrawUiLabel(layout.title, "Màn " + level.levelId, playLevelStyle);
        DrawPlayBalance(layout.coins, ToyIcon.Coin, totalCoins, UiGold, OpenCoinShop);
        DrawPlayBalance(layout.hints, ToyIcon.Hint, hintUses, DashboardMint, OpenHintShop);
        DrawMoveCount(layout.moves);
        DrawLevelRating(layout.best, GetBestStars(level.levelId));

        DrawToyPlate(layout.dock, UiSurface, DashboardEdge, layout.dock.height * 0.46f, 6f);
        DrawPlayNavigation(ButtonFeedbackRect(layout.back, "show-level-select"), ToyIcon.Back);
        DrawPlayNavigation(ButtonFeedbackRect(layout.settings, "settings:open"), ToyIcon.Settings);
        if (layout.restart.width > 0f)
            DrawBooster(layout.restart, false);
        if (layout.hintAction.width > 0f)
            DrawBooster(layout.hintAction, true, layout.hints);
    }

    private void DrawPlayBalance(Rect rect, ToyIcon icon, int count, Color fill, string shopAction)
    {
        DrawUiPanel(rect, fill, rect.height * 0.5f);
        float side = Mathf.Min(rect.height - 9f, rect.width * 0.23f);
        DrawToyIcon(new Rect(rect.x + 5f, rect.center.y - side * 0.5f, side, side), icon);
        DrawUiLabel(Rect.MinMaxRect(rect.x + side + 7f, rect.y, DrawBalancePlus(rect, shopAction), rect.yMax), count.ToString(), playCountStyle);
    }

    private void DrawMoveCount(Rect rect)
    {
        DrawUiPanel(rect, DashboardMint, 23f);
        float iconSize = rect.width >= 215f ? 51f : 36f;
        float x = rect.x + 13f;
        DrawToyIcon(new Rect(x, rect.center.y - iconSize * 0.5f, iconSize, iconSize), ToyIcon.Steps);
        x += iconSize + 9f;
        DrawUiLabel(Rect.MinMaxRect(x, rect.y + 4f, rect.xMax - 4f, rect.y + 38f), "Nước đi", playLabelStyle);
        DrawUiLabel(Rect.MinMaxRect(x, rect.y + 36f, rect.xMax - 5f, rect.yMax - 3f),
            moveCount.ToString(), playValueStyle);
    }

    private void DrawLevelRating(Rect rect, int earned)
    {
        DrawUiPanel(rect, UiGold, 23f);
        DrawUiLabel(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, 34f), "Sao tốt nhất", ratingLabelStyle);
        const float size = 38f, gap = 5f;
        float left = rect.center.x - (3f * size + 2f * gap) * 0.5f;
        float top = rect.y + 39f;
        for (int i = 0; i < 3; i++)
            DrawToyIcon(new Rect(left + i * (size + gap), top, size, size), ToyIcon.Star);

        earned = Mathf.Clamp(earned, 0, 3);
        if (earned < 3)
        {
            // Ghost the unearned slots with the same colour as the rating card.
            Color veil = UiGold;
            veil.a = 0.66f;
            DrawUiPanel(Rect.MinMaxRect(left + earned * (size + gap), top,
                left + 3f * size + 2f * gap, top + size), veil, 0f);
        }
    }

    private void DrawPlayNavigation(Rect rect, ToyIcon icon)
    {
        DrawToyPlate(rect, DashboardMint, DashboardEdge, rect.height * 0.5f, 4f);
        float side = rect.height * 0.59f;
        DrawToyIcon(new Rect(rect.center.x - side * 0.5f, rect.center.y - side * 0.5f - 1f, side, side), icon);
    }

    private const float HintGiftDuration = 1.15f;
    private const float HintTapPeriod = 2.4f;
    private const float HintSwipePeriod = 4f;

    private void DrawHintButtonGesture(Rect face, Rect balance)
    {
        float age = (float)(Time.unscaledTimeAsDouble - hintGestureStart);
        float phase = Mathf.Repeat(Mathf.Max(0f, age - HintGiftDuration), HintTapPeriod);
        float approach = Mathf.SmoothStep(0f, 1f, phase / 0.67f);
        float lift = Mathf.SmoothStep(0f, 1f, (phase - 1.22f) / 0.55f);
        float contact = Mathf.SmoothStep(0f, 1f, (phase - 0.52f) / 0.18f) * (1f - lift);
        uiLayer.HintTapFocus(new Rect(0f, 0f, Screen.width, Screen.height), UiPixelRect(face),
            Mathf.SmoothStep(0.15f, 1f, age / HintGiftDuration), contact);

        if (age < HintGiftDuration)
        {
            float flight = Mathf.SmoothStep(0f, 1f, (age - 0.10f) / 0.91f);
            Vector2 source = new Vector2(balance.x + balance.height * 0.5f, balance.center.y);
            Vector2 at = Vector2.Lerp(source, face.center, flight);
            at.x -= Mathf.Min(110f, Mathf.Abs(source.y - face.y) * 0.16f) * Mathf.Sin(Mathf.PI * flight);
            float size = Mathf.Lerp(38f, face.width * 0.98f, flight) + 15f * Mathf.Sin(Mathf.PI * flight);
            Rect token = new Rect(at - Vector2.one * (size * 0.5f), Vector2.one * size);
            DrawToyPlate(token, UiGold, DashboardEdge, size * 0.5f, 3f);
            DrawToyIcon(token, ToyIcon.Hint);
            return;
        }

        // Approach from above and to the right so the wrist stays clear of the button label.
        Vector2 touch = face.center + new Vector2(0.22f, -0.09f) * face.width;
        Vector2 finger = touch + new Vector2(0.50f, -0.64f) * face.width * (1f - approach + lift);
        float visible = Mathf.SmoothStep(0f, 1f, phase / 0.2f) *
            (1f - Mathf.SmoothStep(0f, 1f, (phase - 1.65f) / 0.38f));
        DrawHintHand(finger, face.width * Mathf.Lerp(1.76f, 1.50f, contact), visible, -105f);
    }

    private void DrawHintSwipeGesture(VehicleState car, int delta)
    {
        float phase = Mathf.Repeat((float)(Time.unscaledTimeAsDouble - hintGestureStart), HintSwipePeriod);
        float grab = Mathf.SmoothStep(0f, 1f, (phase - 0.10f) / 0.48f);
        float slide = Mathf.SmoothStep(0f, 1f, (phase - 0.86f) / 1.53f);
        float release = Mathf.SmoothStep(0f, 1f, (phase - 2.78f) / 0.48f);
        float fade = 1f - Mathf.SmoothStep(0f, 1f, (phase - 3.32f) / 0.52f);
        Vector3 screen = gameCamera.WorldToScreenPoint(boardView.VehicleCenter(car));
        Vector2 start = new Vector2(screen.x, Screen.height - screen.y) / uiScale;
        float cell = gameCamera.pixelHeight * BoardView.CellSize / (2f * gameCamera.orthographicSize * uiScale);
        Vector2 direction = GetGuidanceDirection(car, delta);
        Vector2 target = start + direction * (cell * Mathf.Abs(delta));
        Vector2 center = Vector2.Lerp(start, target, slide);
        Vector2 bay = new Vector2(car.length - 0.05f, 0.96f) * cell;
        if (!car.horizontal) bay = new Vector2(bay.y, bay.x);
        uiLayer.HintRouteFocus(new Rect(0f, 0f, Screen.width, Screen.height), start * uiScale, target * uiScale,
            bay * uiScale, Mathf.Abs(delta), cell * uiScale, slide,
            Mathf.SmoothStep(0f, 1f, (phase - 2.24f) / 0.46f) * fade);

        Sprite sprite = boardView.GetHintVehicleArt(car, out float angle, out Color tint);
        if (sprite != null)
        {
            float length = car.length * cell;
            Vector2 size = new Vector2(length, length * sprite.rect.height / sprite.rect.width);
            Rect art = new Rect(center - size * 0.5f, size);
            if (slide > 0f)
            {
                Rect shadow = art;
                shadow.position += new Vector2(0.04f, 0.065f) * cell;
                uiLayer.Image(UiPixelRect(shadow), sprite.texture, new Color(0.08f, 0.19f, 0.23f, 0.36f * fade), -angle);
            }
            tint.a *= fade;
            uiLayer.Image(UiPixelRect(art), sprite.texture, tint, -angle);
        }

        DrawGestureRipple(start, cell * 0.42f, (phase - 0.48f) / 0.48f);
        DrawGestureRipple(target, cell * 0.47f, (phase - 2.72f) / 0.64f);
        Vector2 finger = center + new Vector2(0.18f, 0.10f) * cell
            + new Vector2(0.35f, 0.40f) * cell * (1f - grab + release);
        DrawHintHand(finger, cell * Mathf.Lerp(1.02f, 0.86f, grab * (1f - release)),
            Mathf.Clamp01(phase / 0.2f) * (1f - release));
    }

    private void DrawGestureRipple(Vector2 center, float size, float progress)
    {
        if (progress < 0f || progress >= 1f) return;
        if (guidanceHaloTexture == null) guidanceHaloTexture = CreateGuidanceHaloTexture();
        float radius = Mathf.Lerp(size * 0.32f, size, progress);
        uiLayer.Image(UiPixelRect(new Rect(center - Vector2.one * radius, Vector2.one * (2f * radius))),
            guidanceHaloTexture, new Color(1f, 0.94f, 0.54f, 1f - progress));
    }

    private void DrawHintHand(Vector2 fingertip, float width, float opacity, float angle = 0f)
    {
        if (hintGestureHand == null)
            hintGestureHand = Resources.Load<Texture2D>("ParkingJam/UI/HintGestureHand");
        if (hintGestureHand == null || opacity <= 0f) return;
        float scale = width / 124f;
        Vector2 size = new Vector2(width, 145f * scale);
        Vector2 centerOffset = size * 0.5f - new Vector2(43f, 10f) * scale;
        Vector2 center = fingertip + (Vector2)(Quaternion.Euler(0f, 0f, angle) * centerOffset);
        Rect rect = new Rect(center - size * 0.5f, size);
        Rect shadow = rect;
        shadow.position += new Vector2(2f, 3f);
        uiLayer.Image(UiPixelRect(shadow), hintGestureHand, new Color(0.12f, 0.21f, 0.23f, 0.27f * opacity), angle);
        uiLayer.Image(UiPixelRect(rect), hintGestureHand, new Color(1f, 1f, 1f, opacity), angle);
    }

    private void DrawBooster(Rect rect, bool hint, Rect balance = default)
    {
        bool available = !hint || hintUses > 0;
        bool compact = rect.width < 108f;
        float originalHeight = rect.height;
        rect = ButtonFeedbackRect(rect, hint ? "hint" : "restart");
        float size = 60f * (rect.height / originalHeight);
        Rect face = new Rect(rect.center.x - size * 0.5f, rect.y, size, size);
        if (hint && available && !showWinPopup && !showAudioSettings &&
            (TeachingHint || level.levelId == 6 && idleSeconds >= 20f || level.levelId == 9 && idleSeconds >= 40f))
        {
            float halo = Mathf.Lerp(3f, 6f, Mathf.PingPong(Time.unscaledTime * 0.75f, 1f));
            DrawUiPanel(Rect.MinMaxRect(face.xMin - halo, face.yMin - halo, face.xMax + halo, face.yMax + halo),
                DashboardHoney, size * 0.6f);
        }
        Color tint = hint ? (available ? DashboardHoney : new Color32(222, 222, 209, 255)) : DashboardCoral;
        DrawToyPlate(face, tint, Color.Lerp(tint, UiInk, 0.42f), size * 0.5f, 4f);
        DrawToyIcon(new Rect(face.x + 5f, face.y + 3f, size - 10f, size - 10f), hint ? ToyIcon.Hint : ToyIcon.Restart);
        string caption = hint ? (available || compact ? "Gợi ý" : "Hết gợi ý") : "Chơi lại";
        DrawUiLabel(Rect.MinMaxRect(rect.x, face.yMax, rect.xMax, rect.yMax),
            caption, compact ? compactToolStyle : playToolStyle);
        if (hint && available && TeachingHint && !showAudioSettings && !showWinPopup && draggingIndex < 0)
            DrawHintButtonGesture(face, balance);
    }
}
