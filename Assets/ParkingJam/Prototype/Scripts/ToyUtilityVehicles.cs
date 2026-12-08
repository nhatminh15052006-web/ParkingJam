using UnityEngine;

public sealed partial class BoardView
{
    private static readonly Color ToyUtilityIvory = new Color32(255, 245, 219, 255);
    private static readonly Color ToyUtilityInk = new Color32(50, 58, 91, 255);
    private static readonly Color ToyUtilityMint = new Color32(154, 231, 211, 255);

    private void BuildToyUtilityVehicle(
        GameObject art,
        string vehicleType,
        float length,
        float width,
        Color bodyColor)
    {
        Vector2 bodySize = new Vector2(length, width);
        switch (vehicleType)
        {
            case "pickup":
                BuildToyPickup(art, bodySize, bodyColor);
                break;
            case "boxtruck":
            case "mailtruck":
                BuildToyCargoTruck(art, bodySize, bodyColor, vehicleType == "mailtruck");
                break;
            case "minibus":
            case "schoolbus":
                BuildToyBus(art, bodySize, bodyColor, vehicleType == "schoolbus");
                break;
            default:
                BuildToyVan(art, bodySize, bodyColor, vehicleType == "icecreamvan");
                break;
        }
    }

    private void BuildToyPickup(GameObject art, Vector2 size, Color paint)
    {
        AddUtilityShell(art, "Thùng bán tải", size, new Vector2(-0.20f, 0f),
            new Vector2(0.59f, 0.98f), paint);
        AddUtilityShell(art, "Đầu bán tải", size, new Vector2(0.20f, 0f),
            new Vector2(0.59f, 0.89f), paint);
        AddUtilityPart(art, "Lòng thùng chở đồ", size, -0.27f, 0f, 0.37f, 0.72f,
            Color.Lerp(paint, ToyUtilityInk, 0.69f), 13);
        for (int side = -1; side <= 1; side += 2)
        {
            AddUtilityPart(art, "Gờ sáng lòng thùng", size, -0.27f, side * 0.22f,
                0.29f, 0.057f, Color.Lerp(paint, ToyUtilityIvory, 0.35f), 14);
        }

        AddUtilityPart(art, "Hộp đồ chơi", size, -0.37f, 0.02f, 0.10f, 0.39f,
            ToyUtilityMint, 15);
        AddUtilityPart(art, "Nắp hộp", size, -0.37f, 0.02f, 0.095f, 0.11f,
            ToyUtilityIvory, 16);
        AddToyGlass(art, new Vector2(size.x * 0.16f, 0f),
            new Vector2(size.x * 0.27f, size.y * 0.64f));
        AddUtilityPart(art, "Gờ sáng nắp ca pô", size, 0.37f, 0f, 0.12f, 0.16f,
            Color.Lerp(paint, ToyUtilityIvory, 0.55f), 20);
    }

    private void BuildToyCargoTruck(GameObject art, Vector2 size, Color paint, bool mail)
    {
        AddUtilityShell(art, "Cabin xe tải", size, new Vector2(0.28f, 0f),
            new Vector2(0.43f, 0.82f), paint);
        AddUtilityShell(art, mail ? "Thùng bưu phẩm" : "Thùng xe tải", size,
            new Vector2(-0.19f, 0f), new Vector2(0.61f, 1f), paint);
        Color roof = Color.Lerp(paint, ToyUtilityIvory, mail ? 0.75f : 0.37f);
        AddUtilityPart(art, "Nắp thùng nổi", size, -0.19f, 0f, 0.53f, 0.78f, roof, 13);
        AddUtilityPart(art, "Nẹp thùng trên", size, -0.20f, 0.33f, 0.44f, 0.09f,
            ToyUtilityIvory, 14);
        AddUtilityPart(art, "Thanh nối cabin", size, 0.115f, 0f, 0.028f, 0.79f,
            Color.Lerp(paint, ToyUtilityInk, 0.62f), 14);
        AddToyGlass(art, new Vector2(size.x * 0.28f, 0f),
            new Vector2(size.x * 0.20f, size.y * 0.60f));

        if (mail)
        {
            AddToyEnvelope(art, size);
            return;
        }

        Color moldedRail = Color.Lerp(paint, ToyUtilityIvory, 0.66f);
        for (int i = 0; i < 3; i++)
        {
            AddUtilityPart(art, "Gân thùng hàng", size, -0.34f + i * 0.13f, -0.015f,
                0.025f, 0.49f, moldedRail, 15);
        }
    }

    private void AddToyEnvelope(GameObject art, Vector2 size)
    {
        float x = -size.x * 0.19f;
        Color envelopeBlue = new Color32(64, 107, 172, 255);
        AddToyPart(art, "Huy hiệu bưu phẩm", new Vector2(x, 0f), new Vector2(0.62f, 0.45f),
            envelopeBlue, 15);
        AddToyPart(art, "Phong bì", new Vector2(x, 0f), new Vector2(0.48f, 0.30f),
            new Color32(241, 250, 255, 255), 16);
        AddToyPart(art, "Nếp gấp phong bì trái", new Vector2(x - 0.095f, 0.026f),
            new Vector2(0.21f, 0.042f), envelopeBlue, 17, angle: -29f);
        AddToyPart(art, "Nếp gấp phong bì phải", new Vector2(x + 0.095f, 0.026f),
            new Vector2(0.21f, 0.042f), envelopeBlue, 17, angle: 29f);
    }

    private void BuildToyBus(GameObject art, Vector2 size, Color paint, bool school)
    {
        AddUtilityShell(art, school ? "Thân buýt học đường" : "Thân xe buýt mini", size,
            Vector2.zero, new Vector2(1f, 1f), paint);
        Color roof = Color.Lerp(paint, ToyUtilityIvory, school ? 0.22f : 0.69f);
        AddUtilityPart(art, "Mui bo tròn", size, -0.057f, 0f, 0.78f, 0.73f, roof, 12);
        Color belt = school ? ToyUtilityInk : Color.Lerp(paint, ToyUtilityInk, 0.54f);
        for (int side = -1; side <= 1; side += 2)
        {
            AddUtilityPart(art, "Dải sườn xe buýt", size, -0.035f, side * 0.37f,
                0.81f, 0.108f, belt, 14);
        }

        AddToyGlass(art, new Vector2(size.x * 0.33f, 0f),
            new Vector2(size.x * 0.20f, size.y * 0.64f));
        int windows = school ? 4 : 3;
        for (int i = 0; i < windows; i++)
        {
            float x = school ? -0.34f + i * 0.155f : -0.31f + i * 0.18f;
            AddUtilityPart(art, "Ô kính hành khách", size, x, 0f, 0.126f, 0.48f,
                new Color32(53, 88, 123, 255), 15);
            AddUtilityPart(art, "Vệt sáng cửa sổ", size, x, 0.11f, 0.075f, 0.062f,
                new Color32(124, 207, 223, 255), 16);
        }
    }

    private void BuildToyVan(GameObject art, Vector2 size, Color paint, bool iceCream)
    {
        AddUtilityShell(art, iceCream ? "Thân xe kem" : "Thân xe van", size,
            Vector2.zero, new Vector2(1f, 0.98f), paint);
        AddUtilityPart(art, "Nắp mui nổi", size, -0.13f, 0f, 0.68f, 0.79f,
            Color.Lerp(paint, ToyUtilityIvory, iceCream ? 0.78f : 0.36f), 13);
        AddToyGlass(art, new Vector2(size.x * 0.31f, 0f),
            new Vector2(size.x * 0.22f, size.y * 0.66f));

        if (!iceCream)
        {
            AddUtilityPart(art, "Khung cửa trên mui", size, -0.23f, 0f, 0.26f, 0.58f,
                Color.Lerp(paint, ToyUtilityInk, 0.36f), 15);
            AddUtilityPart(art, "Nắp thông gió", size, -0.23f, 0f, 0.21f, 0.43f,
                Color.Lerp(paint, ToyUtilityIvory, 0.66f), 16);
            AddUtilityPart(art, "Vệt sáng cửa mui", size, -0.23f, 0.09f, 0.16f, 0.062f,
                ToyUtilityIvory, 17);
            return;
        }

        AddToyIceCreamBadge(art, size);
        Color candy = new Color32(224, 97, 156, 255);
        for (int i = 0; i < 5; i++)
        {
            AddUtilityPart(art, "Dải bạt quầy kem", size, -0.32f + i * 0.10f, -0.35f,
                0.107f, 0.20f, i % 2 == 0 ? candy : ToyUtilityIvory, 16);
        }
    }

    private void AddToyIceCreamBadge(GameObject art, Vector2 size)
    {
        float x = -size.x * 0.16f;
        Color wafer = new Color32(172, 107, 63, 255);
        AddToyPart(art, "Nền huy hiệu kem", new Vector2(x, 0.04f), new Vector2(0.67f, 0.47f),
            new Color32(255, 216, 226, 255), 17);
        AddToyPart(art, "Thân ốc quế", new Vector2(x + 0.06f, 0.04f), new Vector2(0.21f, 0.16f),
            new Color32(237, 166, 94, 255), 18);
        AddToyPart(art, "Vệt ốc quế trên", new Vector2(x + 0.11f, 0.085f),
            new Vector2(0.23f, 0.050f), wafer, 19, angle: -27f);
        AddToyPart(art, "Vệt ốc quế dưới", new Vector2(x + 0.11f, -0.005f),
            new Vector2(0.23f, 0.050f), wafer, 19, angle: 27f);
        AddToyPart(art, "Viên kem dâu", new Vector2(x - 0.09f, 0.04f),
            new Vector2(0.24f, 0.27f), new Color32(208, 70, 139, 255), 20, circleSprite);
        AddToyPart(art, "Điểm sáng kem", new Vector2(x - 0.13f, 0.092f),
            new Vector2(0.086f, 0.086f), ToyUtilityIvory, 21, circleSprite);
    }

    private void AddUtilityShell(GameObject art, string name, Vector2 size, Vector2 center,
        Vector2 proportions, Color paint)
    {
        Vector2 position = Vector2.Scale(center, size);
        Vector2 shell = Vector2.Scale(proportions, size);
        AddToyPart(art, name + " • viền", position, shell,
            Color.Lerp(paint, ToyUtilityInk, 0.48f), 10);
        AddToyPart(art, name, position, shell - new Vector2(0.055f, 0.056f), paint, 11);
    }

    private void AddUtilityPart(GameObject art, string name, Vector2 size, float x, float y,
        float length, float width, Color color, int order)
    {
        AddToyPart(art, name, new Vector2(x * size.x, y * size.y),
            new Vector2(length * size.x, width * size.y), color, order);
    }
}
