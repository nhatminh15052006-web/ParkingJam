using UnityEngine;

public sealed partial class ParkingJam
{
    private static readonly Color ShopWood = new Color32(206, 157, 93, 255);
    private static readonly Color ShopCoral = new Color32(242, 128, 103, 255);
    private static readonly Color ShopCanvas = new Color32(255, 224, 167, 255);
    private static readonly Color HintWell = new Color32(211, 239, 223, 255);
    private static readonly Color CoinWell = new Color32(255, 226, 166, 255);
    private GUIStyle shopDescriptionStyle;
    private GUIStyle shopOfferTitleStyle;
    private bool coinShopTab;
    private const string OpenCoinShop = "shop:quick-coins";
    private const string OpenHintShop = "shop:quick-hints";

    // Return the text boundary so the balance never sits beneath the plus.
    private float DrawBalancePlus(Rect balance, string action)
    {
        if (action == null || !ShopUnlocked) return balance.xMax;
        float size = Mathf.Min(42f, balance.height * 0.72f, balance.width * 0.24f);
        Rect badge = new Rect(balance.xMax - size - 5f, balance.center.y - size * 0.5f, size, size);
        float textRight = badge.x - 2f;
        badge = ButtonFeedbackRect(badge, action);
        DrawToyPlate(badge, UiAccent, DashboardEdge, badge.height * 0.5f, 2f);
        float arm = badge.width * 0.54f;
        float stroke = badge.width * 0.13f;
        Vector2 center = badge.center - new Vector2(0f, 1f);
        DrawUiPanel(new Rect(center.x - arm / 2f, center.y - stroke / 2f, arm, stroke), Color.white, stroke / 2f);
        DrawUiPanel(new Rect(center.x - stroke / 2f, center.y - arm / 2f, stroke, arm), Color.white, stroke / 2f);
        return textRight;
    }

    private void DrawShopScreen(
        float left,
        float contentWidth,
        float viewWidth,
        float viewHeight,
        bool landscape)
    {
        EnsureShopStyles();
        shopOfferTitleStyle.fontSize = landscape ? 24 : 30;
        shopDescriptionStyle.fontSize = landscape ? 20 : 25;
        DrawMenuBackdrop(viewWidth, viewHeight);

        Rect header = GetShopHeaderRect(left, contentWidth);
        Rect backButton = GetShopBackRect(left, contentWidth);
        DrawToyPlate(header, UiSurface, ShopWood, 25f, 5f);
        DrawShopAwning(header, landscape);
        float canopyHeight = landscape ? 20f : 34f;
        float iconSize = landscape ? 41f : 62f;
        float centerY = header.center.y + canopyHeight * 0.45f;
        Rect signIcon = new Rect(header.x + 20f, centerY - iconSize * 0.5f, iconSize, iconSize);
        DrawToyIcon(signIcon, ToyIcon.Shop);
        DrawUiLabel(
            new Rect(signIcon.xMax + 10f, centerY - 28f, backButton.x - signIcon.xMax - 20f, 56f),
            "Cửa hàng",
            titleStyle);
        DrawBackButton(ButtonFeedbackRect(backButton, "shop:back"), buttonStyle, interactive: true);

        DrawMetricCard(ShopWalletRect(header, 0, landscape), "Xu", totalCoins.ToString(), OpenCoinShop);
        DrawMetricCard(ShopWalletRect(header, 1, landscape), "Gợi ý", hintUses.ToString(), OpenHintShop);
        DrawMetricCard(ShopWalletRect(header, 2, landscape), "Sao", GetTotalStars().ToString());

        Rect itemsTab = GetShopTabRect(left, contentWidth, false, landscape);
        Rect coinsTab = GetShopTabRect(left, contentWidth, true, landscape);
        itemsTab = ButtonFeedbackRect(itemsTab, "shop:tab:items");
        coinsTab = ButtonFeedbackRect(coinsTab, "shop:tab:coins");
        DrawUiBox(itemsTab, "Vật phẩm", coinShopTab ? buttonStyle : selectedButtonStyle, interactive: true);
        DrawUiBox(coinsTab, "Nạp tiền", coinShopTab ? selectedButtonStyle : buttonStyle, interactive: true);

        int count = CurrentShopOffers.Length;
        for (int index = 0; index < count; index++)
        {
            Rect card = GetShopOfferRect(left, contentWidth, index, landscape);
            DrawShopOffer(card, CurrentShopOffers[index], index, landscape);
        }

        if (!string.IsNullOrEmpty(shopMessage))
        {
            Rect lastCard = GetShopOfferRect(left, contentWidth, count - 1, landscape);
            Rect feedback = new Rect(left, lastCard.yMax + 10f, contentWidth, landscape ? 42f : 64f);
            DrawToyPlate(feedback, UiSurface, ShopWood, 16f, 3f);
            DrawUiLabel(
                new Rect(feedback.x + 16f, feedback.y, feedback.width - 32f, feedback.height),
                shopMessage,
                smallStyle);
        }
    }

    private void DrawShopAwning(Rect header, bool landscape)
    {
        const int stripes = 9;
        float height = landscape ? 21f : 34f;
        Rect canopy = new Rect(header.x + 4f, header.y, header.width - 8f, height);
        float stripeWidth = canopy.width / stripes;
        DrawUiPanel(new Rect(canopy.x, canopy.y + 4f, canopy.width, canopy.height),
            new Color32(170, 107, 68, 255), height * 0.45f);
        for (int i = 0; i < stripes; i++)
        {
            Rect stripe = new Rect(canopy.x + i * stripeWidth, canopy.y, stripeWidth + 0.2f, height);
            DrawUiPanel(stripe, i % 2 == 0 ? ShopCoral : ShopCanvas, height * 0.44f);
        }
        DrawUiPanel(new Rect(canopy.x + 5f, canopy.y + 1f, canopy.width - 10f, 4f),
            new Color32(255, 240, 191, 255), 2f);
    }

    private void DrawShopOffer(Rect card, ShopOffer offer, int index, bool landscape)
    {
        DrawToyPlate(card, UiSurface, ShopWood, 23f, 5f);
        Rect button = GetShopOfferButtonRect(card);
        Rect well = landscape
            ? new Rect(card.x + 13f, card.y + 10f, 68f, button.y - card.y - 16f)
            : new Rect(card.x + 12f, card.center.y - 50f, 88f, 100f);
        DrawShopItem(well, offer.Icon, offer.Bundle);
        float x = well.xMax + 10f;
        float width = (landscape ? card.xMax : button.x) - x - 8f;
        Rect title = new Rect(x, well.y, width, well.height);
        if (offer.Note != null)
        {
            title.height = well.height * 0.57f;
            DrawUiLabel(new Rect(x, title.yMax, width, well.height - title.height), offer.Note, shopDescriptionStyle);
        }
        DrawUiLabel(title, offer.Title, shopOfferTitleStyle);
        bool hintPack = offer.HintCount > 0;
        GUIStyle style = hintPack
            ? (totalCoins >= offer.CoinCost ? selectedButtonStyle : lockedButtonStyle)
            : buttonStyle;
        button = ButtonFeedbackRect(button, ButtonActions.Offers[index]);
        DrawUiBox(button, hintPack ? "Mua · " + offer.Price : offer.Price, style,
            interactive: style != lockedButtonStyle);
    }

    private void DrawShopItem(Rect well, ToyIcon kind, bool bundle)
    {
        bool coins = kind == ToyIcon.Coin;
        DrawUiPanel(well, coins ? CoinWell : HintWell, 16f);
        Vector2 center = well.center;
        float size = Mathf.Min(well.width * 0.72f, well.height * 0.75f);

        DrawUiPanel(new Rect(center.x - size * 0.62f, center.y + size * 0.31f, size * 1.24f, size * 0.16f),
            coins ? new Color32(192, 138, 59, 80) : new Color32(76, 142, 117, 68), size * 0.08f);
        // The bundle and larger purse have a second row, like toys on a shop shelf.
        if (bundle)
        {
            float rear = size * 0.64f;
            DrawToyIcon(new Rect(center.x - size * 0.66f, center.y - size * 0.45f, rear, rear), kind);
            DrawToyIcon(new Rect(center.x + size * 0.02f, center.y - size * 0.48f, rear, rear), kind);
            size *= 0.74f;
            center.y += size * 0.12f;
        }
        DrawToyIcon(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), kind);
    }

    private void EnsureShopStyles()
    {
        if (shopDescriptionStyle != null)
        {
            return;
        }

        shopDescriptionStyle = new GUIStyle(smallStyle)
        {
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.UpperLeft
        };
        SetStateTextColor(shopDescriptionStyle, UiMuted);
        shopOfferTitleStyle = new GUIStyle(subtitleStyle);
    }

    private string GetShopUiAction(
        Vector2 guiPoint,
        float left,
        float contentWidth,
        bool landscape)
    {
        Rect header = GetShopHeaderRect(left, contentWidth);
        if (ShopWalletRect(header, 0, landscape).Contains(guiPoint)) return OpenCoinShop;
        if (ShopWalletRect(header, 1, landscape).Contains(guiPoint)) return OpenHintShop;
        if (GetShopBackRect(left, contentWidth).Contains(guiPoint))
        {
            return "shop:back";
        }

        if (GetShopTabRect(left, contentWidth, false, landscape).Contains(guiPoint))
            return "shop:tab:items";
        if (GetShopTabRect(left, contentWidth, true, landscape).Contains(guiPoint))
            return "shop:tab:coins";

        int count = CurrentShopOffers.Length;
        for (int index = 0; index < count; index++)
        {
            Rect card = GetShopOfferRect(left, contentWidth, index, landscape);
            if (GetShopOfferButtonRect(card).Contains(guiPoint))
            {
                return ButtonActions.Offers[index];
            }
        }

        return UiBackground;
    }

    private static Rect ShopWalletRect(Rect header, int index, bool landscape)
    {
        const float gap = 12f;
        float width = (header.width - 2f * gap) / 3f;
        return new Rect(header.x + index * (width + gap), header.yMax + (landscape ? 8f : 14f),
            width, landscape ? 50f : 66f);
    }

    private static Rect GetShopHeaderRect(float left, float contentWidth)
    {
        bool landscape = IsLandscapeLayout();
        Rect frame = SafeUiFrame();
        float top = frame.y + (landscape ? 8f : Mathf.Max(12f, (frame.height - 1030f) * 0.5f));
        return new Rect(left, top, contentWidth, landscape ? 78f : 124f);
    }

    private static Rect GetShopBackRect(float left, float contentWidth)
    {
        Rect header = GetShopHeaderRect(left, contentWidth);
        bool landscape = IsLandscapeLayout();
        float height = landscape ? 54f : 88f;
        return new Rect(header.xMax - 18f - height, header.center.y + (landscape ? 9f : 15f) - height * 0.5f,
            height, height);
    }

    private static Rect GetShopTabRect(float left, float contentWidth, bool coins, bool landscape)
    {
        Rect header = GetShopHeaderRect(left, contentWidth);
        float y = header.yMax + (landscape ? 8f + 50f + 8f : 14f + 66f + 12f);
        float width = (contentWidth - 12f) * 0.5f;
        return new Rect(coins ? left + width + 12f : left, y, width, landscape ? 52f : 76f);
    }

    private Rect GetShopOfferRect(float left, float contentWidth, int index, bool landscape)
    {
        int columns = landscape ? 2 : 1;
        const float gap = 12f;
        float height = landscape ? 152f : 150f;
        float width = (contentWidth - gap * (columns - 1)) / columns;
        float top = GetShopTabRect(left, contentWidth, false, landscape).yMax + (landscape ? 10f : 14f);
        int rows = (CurrentShopOffers.Length + columns - 1) / columns;
        float available = SafeUiFrame().yMax - top - 16f - gap * (rows - 1);
        height = Mathf.Min(height, available / rows);
        return new Rect(
            left + index % columns * (width + gap),
            top + index / columns * (height + gap),
            width,
            height);
    }

    private static Rect GetShopOfferButtonRect(Rect card)
    {
        if (IsLandscapeLayout())
            return new Rect(card.x + 13f, card.yMax - 62f, card.width - 26f, 52f);
        float width = Mathf.Min(206f, card.width * 0.30f);
        return new Rect(card.xMax - width - 12f, card.center.y - 45f, width, 90f);
    }
}
