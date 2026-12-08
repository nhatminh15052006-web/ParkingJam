using UnityEngine;

public sealed partial class ParkingJam
{
    private struct LevelMenuLayout
    {
        public Rect logo, coins, hints, stars, shop, settings, route, feedback;
        public float nodeSize;
        public bool across;

        public Rect Card(int number)
        {
            Vector2 position = ParkingJamMapRoad.StopPosition(number - 1, across);
            Vector2 center = route.min + Vector2.Scale(position, route.size);
            Vector2 size = new Vector2(nodeSize, nodeSize);
            return new Rect(center - size * 0.5f, size);
        }
    }

    private static LevelMenuLayout GetLevelMenuLayout(Rect frame, bool landscape)
    {
        float width = Mathf.Min(frame.width - 40f, landscape ? 1280f : 860f);
        float left = frame.center.x - width * 0.5f;
        float right = left + width;
        float top = frame.y + 11f;
        float headerHeight = landscape ? 88f : Mathf.Clamp(frame.height * 0.13f, 138f, 196f);
        float headerY = top + headerHeight * 0.5f;
        float footerHeight = landscape ? 62f : 76f;
        float footerY = frame.yMax - footerHeight - 18f;
        float footerInset = landscape ? 32f : 8f;
        float chipHeight = landscape ? 55f : 62f;
        float chipWidth = landscape ? 154f : 145f;
        float balanceWidth = Mathf.Min(chipWidth + 40f, width * 0.5f - headerHeight * 0.78f - footerInset - 5f);
        float shopWidth = landscape ? 205f : 224f;
        var menu = new LevelMenuLayout
        {
            across = landscape,
            logo = new Rect(frame.center.x - headerHeight * 0.78f, top, headerHeight * 1.56f, headerHeight),
            coins = new Rect(left + footerInset, headerY - chipHeight * 0.5f, balanceWidth, chipHeight),
            hints = new Rect(right - footerInset - balanceWidth, headerY - chipHeight * 0.5f, balanceWidth, chipHeight),
            stars = new Rect(left + footerInset, footerY + (footerHeight - chipHeight) * 0.5f, chipWidth + 18f, chipHeight),
            shop = new Rect(frame.center.x - shopWidth * 0.5f, footerY, shopWidth, footerHeight),
            settings = new Rect(right - footerInset - footerHeight, footerY, footerHeight, footerHeight),
            feedback = new Rect(left, footerY - 54f, width, 50f)
        };
        float routeTop = menu.logo.yMax + 11f;
        float routeBottom = menu.feedback.yMin - 5f;
        // The route box contains the centers, leaving room for the rings and badges at its ends.
        menu.nodeSize = landscape
            ? Mathf.Clamp((routeBottom - routeTop) * 0.22f, 78f, 100f)
            : Mathf.Clamp((routeBottom - routeTop) * 0.103f, 83f, 106f);
        float pad = menu.nodeSize * 0.58f;
        menu.route = Rect.MinMaxRect(left + pad, routeTop + pad,
            right - pad, routeBottom - pad);
        return menu;
    }

    private void DrawLevelSelectionScreen(float viewWidth, float viewHeight, LevelMenuLayout menu)
    {
        DrawMenuBackdrop(viewWidth, viewHeight);
        uiLayer.MapRoad(UiPixelRect(menu.route), menu.across, menu.nodeSize * uiScale);
        int current = Mathf.Min(highestUnlockedLevel, LevelCount);
        DrawCurrentParkingBay(ButtonFeedbackRect(GetCurrentParkingBay(menu, current), ButtonActions.Levels[current - 1]));
        for (int n = 1; n <= LevelCount; n++)
            DrawMapStop(ButtonFeedbackRect(menu.Card(n), ButtonActions.Levels[n - 1]), n);

        if (menuLogo != null)
        {
            float fit = Mathf.Min(menu.logo.width / menuLogo.width, menu.logo.height / menuLogo.height);
            Vector2 size = new Vector2(menuLogo.width, menuLogo.height) * fit;
            uiLayer.Image(UiPixelRect(new Rect(menu.logo.center - size * 0.5f, size)), menuLogo, Color.white);
        }

        DrawMapCounter(menu.coins, ToyIcon.Coin, totalCoins.ToString(), OpenCoinShop);
        DrawMapCounter(menu.hints, ToyIcon.Hint, hintUses.ToString(), OpenHintShop);
        DrawMapCounter(menu.stars, ToyIcon.Star, GetTotalStars() + "/30");

        Rect shop = ButtonFeedbackRect(menu.shop, "shop:open");
        DrawToyPlate(shop, ShopUnlocked ? UiAccent : UiMuted, new Color32(19, 80, 83, 255), 34f, 6f);
        float icon = Mathf.Min(49f, shop.height - 14f);
        Rect shopIcon = new Rect(shop.x + 15f, shop.center.y - icon * 0.5f - 2f, icon, icon);
        DrawToyIcon(shopIcon, ShopUnlocked ? ToyIcon.Shop : ToyIcon.Lock);
        DrawUiLabel(Rect.MinMaxRect(shopIcon.xMax + 4f, shop.y, shop.xMax - 12f, shop.yMax - 5f),
            ShopUnlocked ? "Cửa hàng" : "Mở ở màn 3", selectedButtonStyle);
        DrawSettingsButton(menu.settings);

        if (!string.IsNullOrEmpty(statusMessage))
        {
            DrawUiPanel(menu.feedback, new Color32(255, 249, 231, 248), 23f);
            DrawUiLabel(menu.feedback, statusMessage, menuInstructionStyle);
        }
    }

    private void DrawMapCounter(Rect rect, ToyIcon icon, string value, string shopAction = null)
    {
        DrawToyPlate(rect, UiSurface, new Color32(182, 150, 100, 255), rect.height * 0.5f, 4f);
        float size = rect.height * 0.73f;
        Rect badge = new Rect(rect.x + 9f, rect.center.y - size * 0.5f - 1f, size, size);
        DrawToyIcon(badge, icon);
        DrawUiLabel(Rect.MinMaxRect(badge.xMax + 3f, rect.y, DrawBalancePlus(rect, shopAction) - 4f, rect.yMax - 4f),
            value, metricValueStyle);
    }

    private bool HitMapStop(LevelMenuLayout menu, int levelNumber, Vector2 guiPoint)
    {
        return menu.Card(levelNumber).Contains(guiPoint)
            || (levelNumber == Mathf.Min(highestUnlockedLevel, LevelCount)
                && GetCurrentParkingBay(menu, levelNumber).Contains(guiPoint));
    }

    private static Rect GetCurrentParkingBay(LevelMenuLayout menu, int number)
    {
        Rect stop = menu.Card(number);
        float d = stop.width;
        Vector2 size = new Vector2(d * 1.08f, d * 0.57f);
        Vector2 center = stop.center;
        bool preferRight = center.x > menu.route.center.x + menu.route.width * 0.08f;
        Rect Side(bool right) => new Rect(right ? stop.xMax - d * 0.025f : stop.xMin - size.x + d * 0.025f,
            center.y - size.y * 0.5f, size.x, size.y);
        Rect End(bool below) => new Rect(center.x - size.x * 0.5f,
            below ? stop.yMax - d * 0.07f : stop.y - size.y + d * 0.07f, size.x, size.y);
        Rect safe = SafeUiFrame();
        bool Available(Rect bay)
        {
            if (bay.x < safe.x + 8f || bay.xMax > safe.xMax - 8f
                || bay.y < menu.logo.yMax + 3f || bay.yMax > menu.feedback.yMin)
                return false;
            for (int n = 1; n <= LevelCount; n++)
                if (n != number && menu.Card(n).Overlaps(bay))
                    return false;
            return true;
        }

        Rect candidate = Side(preferRight);
        if (Available(candidate)) return candidate;
        candidate = Side(!preferRight);
        if (Available(candidate)) return candidate;
        candidate = End(false);
        return Available(candidate) ? candidate : End(true);
    }

    private void DrawCurrentParkingBay(Rect bay)
    {
        float h = bay.height;
        DrawToyPlate(bay, new Color32(80, 100, 118, 255), new Color32(246, 216, 152, 255),
            h * 0.27f, 4f);
        Color paint = new Color32(249, 245, 218, 255);
        DrawUiPanel(new Rect(bay.x + 5f, bay.y + h * 0.18f, 3f, h * 0.58f), paint, 1.5f);
        DrawUiPanel(new Rect(bay.xMax - 8f, bay.y + h * 0.18f, 3f, h * 0.58f), paint, 1.5f);
        Sprite hero = boardView != null ? boardView.GetMenuCar(true) : null;
        if (hero != null && hero.texture != null)
        {
            float fit = Mathf.Min((bay.width - 15f) / hero.texture.width,
                (bay.height - 8f) / hero.texture.height);
            Vector2 size = new Vector2(hero.texture.width, hero.texture.height) * fit;
            uiLayer.Image(UiPixelRect(new Rect(bay.center - size * 0.5f, size)), hero.texture, Color.white);
        }
        else
        {
            float icon = h * 0.76f;
            DrawToyIcon(new Rect(bay.center.x - icon * 0.5f, bay.center.y - icon * 0.5f, icon, icon), ToyIcon.Flag);
        }
    }

    private void DrawMapStop(Rect rect, int levelNumber)
    {
        bool open = levelNumber <= highestUnlockedLevel;
        bool current = levelNumber == Mathf.Min(highestUnlockedLevel, LevelCount);
        Color face = current ? new Color32(255, 206, 121, 255)
            : open ? new Color32(145, 226, 206, 255) : new Color32(226, 220, 234, 255);
        Color edge = current ? new Color32(207, 114, 69, 255)
            : open ? new Color32(67, 144, 144, 255) : new Color32(151, 143, 170, 255);
        float d = rect.width;
        Rect body = new Rect(rect.x, rect.y + d * 0.08f, d, d * 0.82f);
        Rect rim = Rect.MinMaxRect(body.x - 3f, body.y - 3f, body.xMax + 3f, body.yMax + 3f);
        DrawUiPanel(rim, current ? UiGold : new Color32(255, 248, 227, 255), rim.height * 0.5f);
        DrawToyPlate(body, face, edge, body.height * 0.5f, d * 0.10f);
        Color shine = Color.Lerp(face, Color.white, 0.73f);
        DrawUiPanel(new Rect(body.x + d * 0.23f, body.y + d * 0.064f, d * 0.19f, d * 0.047f),
            shine, d * 0.024f);
        var numberRect = new Rect(body.x + 3f, body.y - 3f, body.width - 6f, body.height - 5f);
        menuCardTitleStyle.fontSize = Mathf.RoundToInt(d * 0.43f);
        DrawUiLabel(numberRect, levelNumber.ToString(), menuCardTitleStyle);

        int stars = GetBestStars(levelNumber);
        if (open && stars > 0)
        {
            float size = d * 0.28f;
            for (int i = 0; i < stars; i++)
            {
                float x = body.center.x + (i - (stars - 1) * 0.5f) * size * 0.83f;
                DrawToyIcon(new Rect(x - size * 0.5f, body.yMax - size * 0.65f, size, size), ToyIcon.Star);
            }
        }
        else if (!open)
        {
            float size = d * 0.29f;
            DrawToyIcon(new Rect(body.xMax - size * 0.78f, body.yMax - size * 0.75f, size, size), ToyIcon.Lock);
        }
    }
}
