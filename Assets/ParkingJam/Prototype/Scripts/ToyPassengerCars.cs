using UnityEngine;

public sealed partial class BoardView
{
    private static readonly Color ToyPassengerCream = new Color32(255, 246, 209, 255);
    private static readonly Color ToyPassengerGlass = new Color32(50, 79, 123, 255);
    private static readonly Color ToyPassengerGlassEdge = new Color32(38, 50, 89, 255);
    private static readonly Color ToyPassengerGlint = new Color32(164, 225, 242, 255);

    private void BuildToyPassengerCar(GameObject art, string vehicleType, float length,
        float width, Color bodyColor)
    {
        Vector2 size = new Vector2(length, width);
        switch (vehicleType)
        {
            case "compact":
                BuildToyCompact(art, size, bodyColor);
                break;
            case "hatchback":
                BuildToyHatchback(art, size, bodyColor);
                break;
            case "coupe":
                BuildToyCoupe(art, size, bodyColor);
                break;
            case "suv":
                BuildToySuv(art, size, bodyColor);
                break;
            case "roadster":
                BuildToyRoadster(art, size, bodyColor);
                break;
            default:
                BuildToySedan(art, size, bodyColor);
                break;
        }
    }

    private void BuildToyCompact(GameObject art, Vector2 size, Color body)
    {
        AddPassengerShell(art, size, body, 0.93f);
        AddPassengerPanel(art, size, "Nắp ca-pô tròn", 0.30f, 0.01f,
            0.29f, 0.63f, Color.Lerp(body, Color.white, 0.26f), 13, circleSprite);
        AddPassengerCabin(art, size, -0.12f, 0.59f, 0.77f,
            Color.Lerp(ToyPassengerCream, body, 0.16f), 0.39f, 0.19f);
        AddPassengerPanel(art, size, "Huy hiệu tròn trên ca-pô", 0.32f, 0f, 0.055f, 0.13f,
            ToyPassengerCream, 20, circleSprite);
    }

    private void BuildToyHatchback(GameObject art, Vector2 size, Color body)
    {
        AddPassengerShell(art, size, body, 1f);
        AddPassengerPanel(art, size, "Đuôi cốp màu đậm", -0.31f, 0f,
            0.29f, 0.84f, Color.Lerp(body, ToyPassengerGlass, 0.26f), 13);
        AddPassengerCabin(art, size, -0.11f, 0.64f, 0.82f,
            Color.Lerp(body, Color.white, 0.46f), 0.43f, 0.24f);
        AddPassengerPanel(art, size, "Tay nắm cửa cốp", -0.415f, 0f, 0.035f, 0.20f,
            ToyPassengerCream, 21);
    }

    private void BuildToyCoupe(GameObject art, Vector2 size, Color body)
    {
        AddPassengerShell(art, size, body, 0.93f);
        AddPassengerPanel(art, size, "Mũi xe màu sáng", 0.28f, 0f,
            0.38f, 0.74f, Color.Lerp(body, Color.white, 0.18f), 13);
        for (int side = -1; side <= 1; side += 2)
        {
            AddPassengerPanel(art, size, "Sọc đua trước", 0.31f, side * 0.09f,
                0.28f, 0.11f, ToyPassengerCream, 14, paintStripeSprite);
            AddPassengerPanel(art, size, "Sọc đua sau", -0.36f, side * 0.09f,
                0.16f, 0.11f, ToyPassengerCream, 14, paintStripeSprite);
        }

        AddPassengerCabin(art, size, -0.085f, 0.51f, 0.69f,
            Color.Lerp(body, Color.white, 0.32f), 0.38f, 0.25f);
        AddPassengerPanel(art, size, "Cánh gió đuôi", -0.443f, 0f, 0.065f, 0.72f,
            Color.Lerp(body, ToyPassengerGlassEdge, 0.27f), 21);
    }

    private void BuildToySedan(GameObject art, Vector2 size, Color body)
    {
        AddPassengerShell(art, size, body, 0.97f);
        Color deck = Color.Lerp(body, Color.white, 0.25f);
        AddPassengerPanel(art, size, "Nắp ca-pô dài", 0.32f, 0f,
            0.28f, 0.73f, deck, 13);
        AddPassengerPanel(art, size, "Nắp cốp sau", -0.351f, 0f,
            0.19f, 0.72f, deck, 13);
        AddPassengerCabin(art, size, -0.025f, 0.54f, 0.73f,
            Color.Lerp(body, ToyPassengerCream, 0.40f), 0.32f, 0.23f);
    }

    private void BuildToySuv(GameObject art, Vector2 size, Color body)
    {
        AddPassengerShell(art, size, body, 1f);
        Color bumper = Color.Lerp(body, ToyPassengerGlassEdge, 0.52f);
        AddPassengerPanel(art, size, "Cản trước dày", 0.456f, 0f, 0.055f, 0.84f, bumper, 14);
        AddPassengerPanel(art, size, "Cản sau dày", -0.456f, 0f, 0.055f, 0.84f, bumper, 14);
        AddPassengerCabin(art, size, -0.10f, 0.67f, 0.82f,
            Color.Lerp(body, ToyPassengerCream, 0.31f), 0.27f, 0.21f);

        Color rail = Color.Lerp(body, ToyPassengerGlassEdge, 0.63f);
        for (int side = -1; side <= 1; side += 2)
        {
            AddPassengerPanel(art, size, "Thanh giá nóc", -0.12f, side * 0.29f,
                0.36f, 0.085f, rail, 22, paintStripeSprite);
        }
        AddPassengerPanel(art, size, "Thanh ngang giá nóc", -0.21f, 0f, 0.038f, 0.58f, rail, 22);
        AddPassengerPanel(art, size, "Thanh ngang giá nóc", -0.045f, 0f, 0.038f, 0.58f, rail, 22);
    }

    private void BuildToyRoadster(GameObject art, Vector2 size, Color body)
    {
        AddPassengerShell(art, size, body, 0.90f);
        AddPassengerPanel(art, size, "Viền khoang mui trần", -0.09f, 0f, 0.52f, 0.81f, body, 13);
        AddPassengerPanel(art, size, "Khoang mui trần", -0.09f, 0f, 0.47f, 0.74f,
            ToyPassengerGlassEdge, 15);
        for (int side = -1; side <= 1; side += 2)
        {
            AddPassengerPanel(art, size, "Ghế bọc kem", -0.13f, side * 0.175f,
                0.20f, 0.25f, ToyPassengerCream, 17);
            AddPassengerPanel(art, size, "Tựa đầu ghế", -0.22f, side * 0.175f,
                0.067f, 0.20f, Color.Lerp(ToyPassengerCream, body, 0.4f), 18);
        }

        AddPassengerPanel(art, size, "Kính chắn gió thấp", 0.13f, 0f, 0.12f, 0.79f,
            ToyPassengerGlass, 20);
        AddPassengerPanel(art, size, "Vệt phản chiếu kính", 0.148f, 0.10f, 0.027f, 0.45f,
            ToyPassengerGlint, 21);
    }

    private void AddPassengerShell(GameObject art, Vector2 size, Color body, float widthFactor)
    {
        Color edge = Color.Lerp(body, ToyPassengerGlassEdge, 0.50f);
        AddPassengerPanel(art, size, "Khung thân đúc", 0f, 0f, 1f, widthFactor, edge, 10);
        AddPassengerPanel(art, size, "Thân xe sơn bóng", 0f, 0.012f, 0.965f,
            widthFactor * 0.91f, body, 11);
        AddPassengerPanel(art, size, "Vệt bóng trên hông", -0.03f, 0.40f * widthFactor,
            0.66f, 0.045f, Color.Lerp(body, Color.white, 0.55f), 12, paintStripeSprite);
    }

    private void AddPassengerCabin(GameObject art, Vector2 size, float center, float length,
        float width, Color roofColor, float frontGlassFraction, float rearGlassFraction)
    {
        AddPassengerPanel(art, size, "Viền kính ca-bin", center, 0f, length, width,
            ToyPassengerGlassEdge, 15);
        AddPassengerPanel(art, size, "Kính xanh bao quanh", center, 0.012f,
            length * 0.96f, width * 0.91f, ToyPassengerGlass, 16);

        float roofFraction = 1f - frontGlassFraction - rearGlassFraction;
        float roofCenter = center + length * (rearGlassFraction - frontGlassFraction) * 0.5f;
        AddPassengerPanel(art, size, "Mui xe", roofCenter, 0f,
            length * roofFraction, width * 0.91f, roofColor, 18);
        AddPassengerPanel(art, size, "Gờ sáng trên mui", roofCenter, width * 0.32f,
            length * roofFraction * 0.68f, 0.054f, Color.Lerp(roofColor, Color.white, 0.58f), 19,
            paintStripeSprite);

        float frontGlassCenter = center + length * (0.47f - frontGlassFraction * 0.50f);
        AddPassengerPanel(art, size, "Phản chiếu kính trước", frontGlassCenter, width * 0.21f,
            length * frontGlassFraction * 0.54f, width * 0.10f, ToyPassengerGlint, 20,
            paintStripeSprite);
    }

    private void AddPassengerPanel(GameObject art, Vector2 bounds, string name, float x, float y,
        float length, float width, Color color, int sortingOrder, Sprite sprite = null)
    {
        AddToyPart(art, name, new Vector2(x * bounds.x, y * bounds.y),
            new Vector2(length * bounds.x, width * bounds.y), color, sortingOrder, sprite);
    }
}
