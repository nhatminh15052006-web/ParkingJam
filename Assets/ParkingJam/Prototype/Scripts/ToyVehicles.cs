using UnityEngine;

public sealed partial class BoardView
{
    private Material coupePaint;
    private Material busPaint;

    private void CreateVehicle(VehicleState vehicle, bool markDirection)
    {
        GameObject carRoot = new GameObject(vehicle.displayName);
        carRoot.transform.SetParent(transform, false);
        carRoot.transform.position = VehicleCenter(vehicle);
        vehicleObjects[vehicle.id] = carRoot;

        string vehicleType = ResolveVehicleType(vehicle);
        Sprite sprite = GetParkingAlleyVehicle(vehicle, vehicleType, out Material paint);
        float angle = vehicle.isTarget ? targetHeading : (vehicle.horizontal ? 0f : 90f);
        if (markDirection && vehicle.isTarget)
        {
            var marker = new GameObject("Hướng ra cổng");
            marker.transform.SetParent(carRoot.transform, false);
            marker.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            Color ivory = new Color32(255, 246, 214, 255);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateChildSprite(marker, "Nét mũi tên", new Vector2(0.75f, side * 0.044f),
                    new Vector2(0.17f, 0.066f), ivory, roundedSprite, 34, -side * 36f);
            }
        }
        if (sprite != null)
        {
            // Each source image includes the clearance around its two- or three-cell body.
            float scale = vehicle.length * CellSize * sprite.pixelsPerUnit / sprite.rect.width;
            Vector2 artScale = Vector2.one * scale;
            CreateChildSprite(carRoot, "Bóng xe", new Vector2(0.025f, -0.045f), artScale,
                new Color32(38, 27, 42, 65), sprite, 8, angle);
            SpriteRenderer body = CreateChildSprite(carRoot, sprite.name, Vector3.zero, artScale,
                paint != null ? ParseColor(vehicle.colorHex) : Color.white, sprite, 10, angle);
            if (paint != null)
            {
                body.sharedMaterial = paint;
            }
            return;
        }

        float length = vehicle.length * CellSize - (vehicleType == "compact" ? 0.24f : 0.14f);
        float width = GetToyVehicleWidth(vehicleType);
        bool useTargetIllustration = vehicle.isTarget && redTargetCarSprite != null;
        if (useTargetIllustration)
        {
            length = vehicle.length * CellSize - 0.10f;
            width = 0.80f;
        }

        Vector2 bodySize = vehicle.horizontal ? new Vector2(length, width) : new Vector2(width, length);
        CreateChildSprite(carRoot, "Bóng xe mềm", new Vector3(0.04f, -0.055f, 0f),
            bodySize + new Vector2(0.09f, 0.085f), new Color32(42, 31, 73, 70),
            roundedSprite, 5);

        if (useTargetIllustration)
        {
            CreateRealisticTargetCar(carRoot, vehicle, bodySize, 10);
            return;
        }

        // All model parts point along local +X. Rotation belongs to the art so
        // the vehicle root still follows the grid position used for dragging.
        GameObject art = new GameObject("Mô hình đồ chơi");
        art.transform.SetParent(carRoot.transform, false);
        art.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

        Color bodyColor = ParseColor(vehicle.colorHex);
        bool utility = Rules.GetVehicleTypeLength(vehicleType) == 3;
        AddToyWheels(art, length, width, utility, vehicleType);
        if (utility)
        {
            BuildToyUtilityVehicle(art, vehicleType, length, width, bodyColor);
        }
        else
        {
            BuildToyPassengerCar(art, vehicleType, length, width, bodyColor);
        }

        AddToyLights(art, length, width, utility);
    }

    public Sprite GetHintVehicleArt(VehicleState vehicle, out float angle, out Color tint)
    {
        angle = vehicle.isTarget ? targetHeading : (vehicle.horizontal ? 0f : 90f);
        Sprite sprite = GetParkingAlleyVehicle(vehicle, ResolveVehicleType(vehicle), out Material paint);
        tint = paint != null ? ParseColor(vehicle.colorHex) : Color.white;
        return sprite;
    }

    public string GetVehicleDisplayName(VehicleState vehicle)
    {
        return vehicleObjects.TryGetValue(vehicle.id, out GameObject car) && car != null
            ? car.name
            : vehicle.displayName;
    }

    private Sprite GetParkingAlleyVehicle(VehicleState vehicle, string vehicleType, out Material paint)
    {
        paint = null;
        if (vehicle.isTarget)
        {
            return heroRed;
        }

        if (vehicle.length == 3)
        {
            if (vehicle.id == "orange") return truckOrange;
            if (busPaint == null) busPaint = Resources.Load<Material>("ParkingJam/Art/BusPaint");
            paint = busPaint;
            return busJade;
        }

        switch (vehicle.id)
        {
            case "green":  return compactGreen;
            case "purple": return coupePurple;
            case "yellow": return taxiYellow;
            case "orange":
            case "brown":
            case "white":
                if (coupePaint == null) coupePaint = Resources.Load<Material>("ParkingJam/Art/CoupePaint");
                paint = coupePaint;
                return coupePurple;
        }

        switch (vehicleType)
        {
            case "coupe":
            case "roadster":
                return coupePurple;
            case "compact":
            case "hatchback":
                return compactGreen;
            default:
                return taxiYellow;
        }
    }

    private static string ResolveVehicleType(VehicleState vehicle)
    {
        string vehicleType = vehicle.vehicleType?.Trim().ToLowerInvariant();
        if (Rules.GetVehicleTypeLength(vehicleType) > 0)
        {
            return vehicleType;
        }

        if (vehicle.length >= 3)
        {
            return "van";
        }

        return vehicle.isTarget ? "sedan" : "compact";
    }

    private static float GetToyVehicleWidth(string vehicleType)
    {
        switch (vehicleType)
        {
            case "compact": return 0.69f;
            case "hatchback": return 0.73f;
            case "coupe": return 0.71f;
            case "roadster": return 0.68f;
            case "suv":
            case "van":
                return 0.80f;
            case "pickup":
            case "boxtruck":
            case "minibus":
            case "schoolbus":
            case "icecreamvan":
            case "mailtruck":
                return 0.82f;
            default:
                return 0.76f;
        }
    }

    private void AddToyWheels(GameObject art, float length, float width, bool utility, string vehicleType)
    {
        Color rubber = new Color32(50, 42, 73, 255);
        Color rim = new Color32(156, 164, 201, 255);
        float axle = length * (utility ? 0.34f : 0.32f);
        float tireLength = utility ? 0.32f : 0.26f;
        float across = width * 0.46f;
        for (int side = -1; side <= 1; side += 2)
        {
            AddToyWheel(art, axle, side, across, tireLength, rubber, rim);
            AddToyWheel(art, -axle, side, across, tireLength, rubber, rim);
            if (vehicleType == "boxtruck")
            {
                AddToyWheel(art, -axle + 0.28f, side, across, tireLength * 0.75f, rubber, rim);
            }
        }
    }

    private void AddToyWheel(GameObject art, float along, int side, float across,
        float tireLength, Color rubber, Color rim)
    {
        AddToyPart(art, "Lốp cao su", new Vector2(along, side * across),
            new Vector2(tireLength, 0.17f), rubber, 8);
        AddToyPart(art, "Viền mâm xe", new Vector2(along, side * (across + 0.055f)),
            new Vector2(tireLength * 0.51f, 0.045f), rim, 9);
    }

    private void AddToyLights(GameObject art, float length, float width, bool utility)
    {
        float front = length * 0.45f;
        float rear = -length * 0.45f;
        float across = width * 0.26f;
        Color lightBase = new Color32(81, 63, 106, 255);
        Vector2 lampSize = utility ? new Vector2(0.15f, 0.18f) : new Vector2(0.13f, 0.16f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 frontLamp = new Vector2(front, side * across);
            Vector2 tailLamp = new Vector2(rear, side * across);
            AddToyPart(art, "Ốp đèn pha", frontLamp, lampSize, lightBase, 24);
            AddToyPart(art, "Đèn pha màu kem", frontLamp, lampSize * 0.71f,
                new Color32(255, 244, 179, 255), 25);
            AddToyPart(art, "Đèn hậu san hô", tailLamp, lampSize * 0.80f,
                new Color32(237, 87, 120, 255), 24);
        }
    }

    private void AddToyGlass(GameObject parent, Vector2 center, Vector2 size)
    {
        AddToyPart(parent, "Viền kính", center, size + new Vector2(0.045f, 0.045f),
            new Color32(47, 47, 85, 255), 17);
        AddToyPart(parent, "Kính xanh", center, size, new Color32(69, 117, 151, 255), 18);
        AddToyPart(parent, "Ánh sáng trên kính",
            center + new Vector2(size.x * 0.16f, size.y * 0.26f),
            new Vector2(size.x * 0.42f, 0.036f), new Color32(181, 231, 246, 255), 19);
    }

    private void AddToyPart(GameObject parent, string name, Vector2 center, Vector2 size,
        Color color, int order, Sprite sprite = null, float angle = 0f)
    {
        CreateChildSprite(parent, name, center, size, color, sprite ?? roundedSprite, order, angle);
    }
}
