using UnityEngine;

public sealed partial class ParkingJam
{
    private struct PurchaseDialogLayout
    {
        public Rect panel, primary, cancel;
    }

    private static PurchaseDialogLayout GetPurchaseDialogLayout(bool confirming)
    {
        Rect safe = SafeUiFrame();
        float width = Mathf.Min(568f, safe.width - 40f);
        const float height = 328f;
        Rect panel = new Rect(safe.center.x - width * 0.5f, safe.center.y - height * 0.5f, width, height);
        const float pad = 24f, gap = 14f, buttonHeight = 76f;
        float y = panel.yMax - pad - buttonHeight;
        float innerWidth = width - 2f * pad;
        float cancelWidth = (innerWidth - gap) * 0.40f;
        Rect cancel = new Rect(panel.x + pad, y, cancelWidth, buttonHeight);
        float primaryWidth = confirming ? innerWidth - gap - cancelWidth : Mathf.Min(248f, innerWidth);
        float primaryX = confirming ? cancel.xMax + gap : panel.center.x - primaryWidth * 0.5f;
        return new PurchaseDialogLayout
        {
            panel = panel,
            cancel = cancel,
            primary = new Rect(primaryX, y, primaryWidth, buttonHeight)
        };
    }

    private string GetPurchaseDialogAction(Vector2 guiPoint)
    {
        bool confirming = purchaseDialog == PurchaseDialog.Confirm;
        PurchaseDialogLayout layout = GetPurchaseDialogLayout(confirming);
        if (confirming && layout.cancel.Contains(guiPoint))
            return "shop:cancel";
        if (layout.primary.Contains(guiPoint))
            return confirming ? "shop:confirm" : "shop:done";
        return UiBackground;
    }

    private void DrawPurchaseDialog(float viewWidth, float viewHeight)
    {
        bool confirming = purchaseDialog == PurchaseDialog.Confirm;
        PurchaseDialogLayout layout = GetPurchaseDialogLayout(confirming);
        Rect panel = layout.panel;
        DrawUiPanel(new Rect(0f, 0f, viewWidth, viewHeight), new Color32(24, 49, 53, 170), 0f);
        DrawToyPlate(panel, UiSurface, confirming ? ShopWood : UiAccent, 32f, 7f);
        DrawUiLabel(new Rect(panel.x + 16f, panel.y + 13f, panel.width - 32f, 62f),
            confirming ? "Xác nhận mua?" : "Mua thành công!", winTitleStyle);

        Rect row = new Rect(panel.x + 24f, panel.y + 84f, panel.width - 48f, 122f);
        DrawUiPanel(row, confirming ? UiGold : UiMint, 19f);
        Rect icon = new Rect(row.x + 12f, row.center.y - 45f, 90f, 90f);
        DrawShopItem(icon, purchaseOffer.Icon, purchaseOffer.Bundle);
        float textX = icon.xMax + 16f;
        Rect item = Rect.MinMaxRect(textX, row.y + 12f, row.xMax - 10f, row.center.y + 2f);
        DrawUiLabel(item, confirming ? purchaseOffer.Title : "Đã nhận " + purchaseOffer.Title, metricValueStyle);
        Rect detail = Rect.MinMaxRect(textX, row.center.y + 1f, row.xMax - 10f, row.yMax - 10f);
        DrawUiLabel(detail, confirming ? "Dùng " + purchaseOffer.Price : "Hiện có " + hintUses + " lượt gợi ý",
            subtitleStyle);

        if (confirming)
            DrawUiBox(ButtonFeedbackRect(layout.cancel, "shop:cancel"), "Hủy", buttonStyle, interactive: true);
        Rect primary = ButtonFeedbackRect(layout.primary, confirming ? "shop:confirm" : "shop:done");
        DrawUiBox(primary, confirming ? "Xác nhận" : "Xong", selectedButtonStyle, interactive: true);
    }
}
