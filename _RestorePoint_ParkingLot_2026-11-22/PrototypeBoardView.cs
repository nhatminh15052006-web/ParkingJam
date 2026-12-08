using System.Collections.Generic;
using UnityEngine;

public sealed class PrototypeBoardView : MonoBehaviour
{
    public const float CellSize = 1f;

    private readonly Dictionary<string, GameObject> vehicleObjects =
        new Dictionary<string, GameObject>();
    private readonly List<Texture2D> generatedTextures =
        new List<Texture2D>();
    private readonly List<Sprite> generatedSprites =
        new List<Sprite>();

    private Sprite squareSprite;
    private Sprite roundedSprite;
    private Sprite circleSprite;
    private Sprite backdropSprite;
    private int boardWidth;
    private int boardHeight;

    public void Build(
        PrototypeLevelData level,
        IList<PrototypeVehicleState> vehicles)
    {
        ClearVisuals();
        EnsureSprites();

        boardWidth = level.width;
        boardHeight = level.height;

        CreateBackdrop();
        CreateSpriteRect(
            "Bóng đổ bãi xe",
            new Vector3(0.02f, -0.13f, 0f),
            new Vector2(boardWidth + 0.58f, boardHeight + 0.58f),
            new Color(0.03f, 0.08f, 0.10f, 0.38f),
            roundedSprite,
            -30);
        CreateSpriteRect(
            "Viền bãi xe",
            Vector3.zero,
            new Vector2(boardWidth + 0.34f, boardHeight + 0.34f),
            new Color(0.31f, 0.43f, 0.47f),
            roundedSprite,
            -25);
        CreateSpriteRect(
            "Nền bãi xe",
            Vector3.zero,
            new Vector2(boardWidth + 0.20f, boardHeight + 0.20f),
            new Color(0.12f, 0.20f, 0.23f),
            roundedSprite,
            -24);

        BuildParkingTiles();
        BuildExit(level.exitRow);
        BuildObstacles(level.obstacles);

        for (int i = 0; i < vehicles.Count; i++)
        {
            CreateVehicle(vehicles[i]);
        }
    }

    public int HitTest(Vector2 worldPoint, IList<PrototypeVehicleState> vehicles)
    {
        for (int i = vehicles.Count - 1; i >= 0; i--)
        {
            PrototypeVehicleState vehicle = vehicles[i];
            Vector3 center = VehicleCenter(vehicle);
            Vector2 size = VehicleSize(vehicle);

            if (Mathf.Abs(worldPoint.x - center.x) <= size.x * 0.5f &&
                Mathf.Abs(worldPoint.y - center.y) <= size.y * 0.5f)
            {
                return i;
            }
        }

        return -1;
    }

    public void RenderVehicle(PrototypeVehicleState vehicle)
    {
        if (vehicle == null ||
            !vehicleObjects.TryGetValue(vehicle.id, out GameObject vehicleObject))
        {
            return;
        }

        vehicleObject.transform.position = VehicleCenter(vehicle);
    }

    public Vector3 CellCenter(int column, int row)
    {
        float x = column - (boardWidth - 1) * 0.5f;
        float y = (boardHeight - 1) * 0.5f - row;
        return new Vector3(x * CellSize, y * CellSize, 0f);
    }

    public Vector3 VehicleCenter(PrototypeVehicleState vehicle)
    {
        float column = vehicle.column +
            (vehicle.horizontal ? (vehicle.length - 1) * 0.5f : 0f);
        float row = vehicle.row +
            (vehicle.horizontal ? 0f : (vehicle.length - 1) * 0.5f);

        float x = column - (boardWidth - 1) * 0.5f;
        float y = (boardHeight - 1) * 0.5f - row;
        return new Vector3(x * CellSize, y * CellSize, 0f);
    }

    private void BuildParkingTiles()
    {
        for (int row = 0; row < boardHeight; row++)
        {
            for (int column = 0; column < boardWidth; column++)
            {
                Vector3 position = CellCenter(column, row);
                Color tileColor = (row + column) % 2 == 0
                    ? new Color(0.78f, 0.84f, 0.83f)
                    : new Color(0.73f, 0.80f, 0.80f);

                CreateSpriteRect(
                    "Bóng ô đỗ " + row + "-" + column,
                    position + new Vector3(0f, -0.035f, 0f),
                    new Vector2(0.96f, 0.96f),
                    new Color(0.06f, 0.12f, 0.14f, 0.24f),
                    roundedSprite,
                    -22);
                CreateSpriteRect(
                    "Ô đỗ " + row + "-" + column,
                    position,
                    new Vector2(0.92f, 0.92f),
                    tileColor,
                    roundedSprite,
                    -20);

                CreateSpriteRect(
                    "Vạch sơn ô đỗ " + row + "-" + column,
                    position + new Vector3(0f, 0.37f, 0f),
                    new Vector2(0.67f, 0.025f),
                    new Color(0.31f, 0.47f, 0.47f, 0.42f),
                    squareSprite,
                    -19);
            }
        }
    }

    private void BuildExit(int exitRow)
    {
        Vector3 gateCell = CellCenter(boardWidth - 1, exitRow);
        Vector3 gatePosition = gateCell + new Vector3(0.58f, 0f, 0f);

        CreateSpriteRect(
            "Vùng sáng cổng ra",
            gatePosition,
            new Vector2(0.56f, 1.06f),
            new Color(0.12f, 0.88f, 0.62f, 0.16f),
            circleSprite,
            -2);
        CreateSpriteRect(
            "Khung cổng ra",
            gatePosition,
            new Vector2(0.28f, 1.00f),
            new Color(0.07f, 0.23f, 0.22f),
            roundedSprite,
            1);
        CreateSpriteRect(
            "Cổng thoát",
            gatePosition,
            new Vector2(0.14f, 0.84f),
            new Color(0.30f, 0.86f, 0.60f),
            roundedSprite,
            2);

        for (int i = 0; i < 4; i++)
        {
            float offsetY = -0.27f + i * 0.18f;
            CreateSpriteRect(
                "Đèn cổng " + i,
                gatePosition + new Vector3(0f, offsetY, 0f),
                new Vector2(0.15f, 0.055f),
                i % 2 == 0
                    ? new Color(0.91f, 1f, 0.72f)
                    : new Color(0.84f, 0.97f, 0.63f),
                roundedSprite,
                3);
        }

        Vector3 arrowPosition = gatePosition + new Vector3(0.31f, 0f, 0f);
        CreateRotatedRect(
            "Mũi tên cổng trên",
            arrowPosition + new Vector3(0f, 0.11f, 0f),
            new Vector2(0.23f, 0.035f),
            new Color(0.48f, 0.93f, 0.68f, 0.82f),
            32f,
            roundedSprite,
            2);
        CreateRotatedRect(
            "Mũi tên cổng dưới",
            arrowPosition + new Vector3(0f, -0.11f, 0f),
            new Vector2(0.23f, 0.035f),
            new Color(0.48f, 0.93f, 0.68f, 0.82f),
            -32f,
            roundedSprite,
            2);
    }

    private void BuildObstacles(PrototypeObstacleData[] obstacles)
    {
        if (obstacles == null)
        {
            return;
        }

        foreach (PrototypeObstacleData obstacle in obstacles)
        {
            if (obstacle == null)
            {
                continue;
            }

            Vector3 center = CellCenter(obstacle.column, obstacle.row);
            CreateSpriteRect(
                "Bóng trụ " + obstacle.id,
                center + new Vector3(0.04f, -0.08f, 0f),
                new Vector2(0.88f, 0.88f),
                new Color(0.04f, 0.09f, 0.11f, 0.40f),
                circleSprite,
                3);
            CreateSpriteRect(
                "Đế trụ " + obstacle.id,
                center,
                new Vector2(0.82f, 0.82f),
                new Color(0.27f, 0.36f, 0.39f),
                circleSprite,
                4);
            CreateSpriteRect(
                "Trụ bê tông " + obstacle.id,
                center + new Vector3(0f, 0.025f, 0f),
                new Vector2(0.69f, 0.69f),
                new Color(0.63f, 0.70f, 0.69f),
                circleSprite,
                5);
            CreateSpriteRect(
                "Mặt trụ " + obstacle.id,
                center + new Vector3(-0.02f, 0.07f, 0f),
                new Vector2(0.48f, 0.48f),
                new Color(0.76f, 0.82f, 0.80f),
                circleSprite,
                6);
            CreateSpriteRect(
                "Vệt sáng trụ " + obstacle.id,
                center + new Vector3(-0.11f, 0.17f, 0f),
                new Vector2(0.16f, 0.08f),
                new Color(1f, 1f, 1f, 0.58f),
                circleSprite,
                7);
            CreateSpriteRect(
                "Tâm trụ " + obstacle.id,
                center + new Vector3(0.02f, -0.03f, 0f),
                new Vector2(0.10f, 0.10f),
                new Color(0.83f, 0.58f, 0.24f),
                circleSprite,
                7);
        }
    }

    private void CreateBackdrop()
    {
        Camera camera = Camera.main;
        float size = camera != null && camera.orthographic
            ? camera.orthographicSize
            : Mathf.Max(boardWidth, boardHeight);
        float aspect = camera != null && camera.aspect > 0f
            ? camera.aspect
            : 1f;

        CreateSpriteRect(
            "Nền gara chuyển sắc",
            new Vector3(0f, 0f, 1f),
            new Vector2(size * 2f * aspect + 8f, size * 2f + 8f),
            Color.white,
            backdropSprite,
            -100);
    }

    private void CreateVehicle(PrototypeVehicleState vehicle)
    {
        string vehicleType = ResolveVehicleType(vehicle);
        Vector2 bodySize = GetVisualBodySize(vehicle, vehicleType);
        Color bodyColor = ParseColor(vehicle.colorHex);
        Color outlineColor = Color.Lerp(bodyColor, new Color(0.04f, 0.10f, 0.13f), 0.70f);
        int baseOrder = 10;

        GameObject carRoot = new GameObject(vehicle.displayName);
        carRoot.transform.SetParent(transform, false);
        carRoot.transform.position = VehicleCenter(vehicle);
        vehicleObjects[vehicle.id] = carRoot;

        CreateChildSprite(
            carRoot,
            "Bóng đổ xe",
            new Vector3(0.08f, -0.10f, 0f),
            bodySize + new Vector2(0.20f, 0.20f),
            new Color(0.02f, 0.06f, 0.08f, 0.36f),
            roundedSprite,
            5);

        if (vehicle.isTarget)
        {
            CreateChildSprite(
                carRoot,
                "Viền phát sáng mục tiêu",
                Vector3.zero,
                bodySize + new Vector2(0.18f, 0.18f),
                new Color(1f, 0.80f, 0.30f, 0.72f),
                roundedSprite,
                6);
        }

        CreateChildSprite(
            carRoot,
            "Viền thân xe",
            Vector3.zero,
            bodySize + new Vector2(0.08f, 0.08f),
            outlineColor,
            roundedSprite,
            8);

        AddWheels(carRoot, bodySize, vehicle.horizontal, vehicle.length, vehicleType);

        CreateChildSprite(
            carRoot,
            "Thân xe",
            new Vector3(0f, 0f, -0.01f),
            bodySize,
            bodyColor,
            roundedSprite,
            baseOrder);

        AddCabin(carRoot, bodySize, vehicle.horizontal, bodyColor, vehicleType);
        AddBodyHighlights(carRoot, bodySize, vehicle.horizontal, vehicleType);
        AddLights(carRoot, bodySize, vehicle.horizontal);
    }

    private void AddWheels(
        GameObject carRoot,
        Vector2 bodySize,
        bool horizontal,
        int vehicleLength,
        string vehicleType)
    {
        float lengthAxisSize = horizontal ? bodySize.x : bodySize.y;
        float sideOffset = (horizontal ? bodySize.y : bodySize.x) * 0.43f;
        float tireLength = vehicleType == "minibus" || vehicleType == "boxtruck"
            ? 0.25f
            : 0.21f;
        const int axleCount = 2;
        float axleSpread = vehicleLength >= 3 ? 0.34f : 0.30f;
        Vector2 wheelSize = OrientedSize(horizontal, tireLength, 0.14f);

        for (int axle = 0; axle < axleCount; axle++)
        {
            float axleFraction = axle == 0 ? -axleSpread : axleSpread;
            float along = axleFraction * lengthAxisSize;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 localPosition = OrientedPosition(
                    horizontal,
                    along,
                    side * sideOffset);
                CreateChildSprite(
                    carRoot,
                    "Bánh xe",
                    localPosition,
                    wheelSize,
                    new Color(0.07f, 0.12f, 0.14f),
                    roundedSprite,
                    9);
                CreateChildSprite(
                    carRoot,
                    "Lõi bánh xe",
                    localPosition + new Vector3(0f, 0f, -0.01f),
                    wheelSize * 0.42f,
                    new Color(0.37f, 0.48f, 0.50f),
                    roundedSprite,
                    11);

                if (vehicleType == "boxtruck" && axle == 0)
                {
                    Vector3 dualWheelPosition = OrientedPosition(
                        horizontal,
                        along - 0.055f,
                        side * sideOffset);
                    CreateChildSprite(
                        carRoot,
                        "Bánh kép xe tải",
                        dualWheelPosition,
                        wheelSize,
                        new Color(0.07f, 0.12f, 0.14f),
                        roundedSprite,
                        9);
                }
            }
        }
    }

    private void AddCabin(
        GameObject carRoot,
        Vector2 bodySize,
        bool horizontal,
        Color bodyColor,
        string vehicleType)
    {
        float lengthAxis = horizontal ? bodySize.x : bodySize.y;
        float acrossAxis = horizontal ? bodySize.y : bodySize.x;
        float windowLength = 0.48f;
        float windowAcross = 0.62f;
        float cabinOffset = 0f;

        switch (vehicleType)
        {
            case "compact":
                windowLength = 0.55f;
                windowAcross = 0.67f;
                cabinOffset = -0.025f;
                break;
            case "hatchback":
                windowLength = 0.57f;
                windowAcross = 0.66f;
                cabinOffset = -0.04f;
                break;
            case "coupe":
                windowLength = 0.39f;
                windowAcross = 0.56f;
                cabinOffset = -0.09f;
                break;
            case "suv":
                windowLength = 0.50f;
                windowAcross = 0.69f;
                break;
            case "pickup":
                windowLength = 0.33f;
                windowAcross = 0.59f;
                cabinOffset = 0.24f;
                break;
            case "van":
                windowLength = 0.25f;
                windowAcross = 0.68f;
                cabinOffset = 0.30f;
                AddCargoRoof(carRoot, bodySize, horizontal, bodyColor, vehicleType);
                break;
            case "boxtruck":
                windowLength = 0.22f;
                windowAcross = 0.69f;
                cabinOffset = 0.31f;
                AddCargoRoof(carRoot, bodySize, horizontal, bodyColor, vehicleType);
                break;
            case "minibus":
                windowLength = 0.20f;
                windowAcross = 0.70f;
                cabinOffset = 0.33f;
                AddMinibusWindows(carRoot, bodySize, horizontal, bodyColor);
                break;
        }

        if (vehicleType == "pickup")
        {
            AddPickupBed(carRoot, bodySize, horizontal, bodyColor);
        }

        Vector3 windowPosition = OrientedPosition(
            horizontal,
            lengthAxis * cabinOffset,
            0f,
            -0.02f);
        AddGlassPanel(
            carRoot,
            bodySize,
            horizontal,
            bodyColor,
            "Kính ca-bin",
            windowLength,
            windowAcross,
            cabinOffset,
            windowPosition);

        if (vehicleType == "suv")
        {
            AddRoofRails(carRoot, bodySize, horizontal);
        }
        else if (vehicleType == "sedan")
        {
            float across = acrossAxis * 0.56f;
            Vector2 dividerSize = OrientedSize(horizontal, 0.025f, across);
            CreateChildSprite(
                carRoot,
                "Vách kính sedan",
                OrientedPosition(horizontal, lengthAxis * 0.04f, 0f, -0.03f),
                dividerSize,
                Color.Lerp(bodyColor, new Color(0.06f, 0.18f, 0.22f), 0.36f),
                roundedSprite,
                14);
        }
    }

    private void AddGlassPanel(
        GameObject carRoot,
        Vector2 bodySize,
        bool horizontal,
        Color bodyColor,
        string panelName,
        float lengthFraction,
        float acrossFraction,
        float alongFraction,
        Vector3 panelPosition)
    {
        float lengthAxis = horizontal ? bodySize.x : bodySize.y;
        float acrossAxis = horizontal ? bodySize.y : bodySize.x;
        Vector2 windowSize = OrientedSize(
            horizontal,
            lengthAxis * lengthFraction,
            acrossAxis * acrossFraction);

        CreateChildSprite(
            carRoot,
            panelName + " • viền",
            panelPosition,
            windowSize + new Vector2(0.06f, 0.06f),
            Color.Lerp(bodyColor, new Color(0.04f, 0.10f, 0.13f), 0.78f),
            roundedSprite,
            11);
        CreateChildSprite(
            carRoot,
            panelName,
            panelPosition + new Vector3(0f, 0f, -0.01f),
            windowSize,
            new Color(0.09f, 0.23f, 0.29f, 0.96f),
            roundedSprite,
            12);

        Vector2 reflectionSize = OrientedSize(
            horizontal,
            lengthAxis * lengthFraction * 0.68f,
            0.035f);
        Vector3 reflectionPosition = OrientedPosition(
            horizontal,
            lengthAxis * alongFraction,
            acrossAxis * acrossFraction * 0.29f,
            -0.02f);
        CreateChildSprite(
            carRoot,
            panelName + " • phản chiếu",
            reflectionPosition,
            reflectionSize,
            new Color(0.63f, 0.91f, 0.96f, 0.78f),
            roundedSprite,
            13);
    }

    private void AddCargoRoof(
        GameObject carRoot,
        Vector2 bodySize,
        bool horizontal,
        Color bodyColor,
        string vehicleType)
    {
        float lengthAxis = horizontal ? bodySize.x : bodySize.y;
        float acrossAxis = horizontal ? bodySize.y : bodySize.x;
        float cargoLength = vehicleType == "boxtruck" ? 0.60f : 0.49f;
        float cargoOffset = vehicleType == "boxtruck" ? -0.19f : -0.25f;
        float cargoAcross = vehicleType == "boxtruck" ? 0.75f : 0.70f;
        Vector2 cargoSize = OrientedSize(
            horizontal,
            lengthAxis * cargoLength,
            acrossAxis * cargoAcross);
        Vector3 cargoPosition = OrientedPosition(
            horizontal,
            lengthAxis * cargoOffset,
            0f,
            -0.02f);

        CreateChildSprite(
            carRoot,
            vehicleType == "boxtruck" ? "Thùng hàng" : "Mui xe van",
            cargoPosition,
            cargoSize,
            Color.Lerp(bodyColor, new Color(0.91f, 0.93f, 0.87f), 0.13f),
            roundedSprite,
            11);

        float seamAlong = lengthAxis * (cargoOffset + cargoLength * 0.46f);
        CreateChildSprite(
            carRoot,
            "Gờ khoang hàng",
            OrientedPosition(horizontal, seamAlong, 0f, -0.03f),
            OrientedSize(horizontal, 0.035f, acrossAxis * cargoAcross * 0.82f),
            Color.Lerp(new Color(0.03f, 0.08f, 0.10f), Color.white, 0.32f),
            roundedSprite,
            12);
    }

    private void AddMinibusWindows(
        GameObject carRoot,
        Vector2 bodySize,
        bool horizontal,
        Color bodyColor)
    {
        float lengthAxis = horizontal ? bodySize.x : bodySize.y;
        float acrossAxis = horizontal ? bodySize.y : bodySize.x;
        const float bandLength = 0.55f;
        const float bandAcross = 0.64f;
        const float bandOffset = -0.035f;
        Vector3 bandPosition = OrientedPosition(
            horizontal,
            lengthAxis * bandOffset,
            0f,
            -0.02f);
        AddGlassPanel(
            carRoot,
            bodySize,
            horizontal,
            bodyColor,
            "Dải cửa sổ minibus",
            bandLength,
            bandAcross,
            bandOffset,
            bandPosition);

        for (int divider = 1; divider <= 2; divider++)
        {
            float along = lengthAxis * (bandOffset + bandLength * (divider / 3f - 0.5f));
            CreateChildSprite(
                carRoot,
                "Trụ cửa sổ minibus",
                OrientedPosition(horizontal, along, 0f, -0.035f),
                OrientedSize(horizontal, 0.035f, acrossAxis * bandAcross * 0.9f),
                Color.Lerp(bodyColor, new Color(0.04f, 0.11f, 0.14f), 0.75f),
                roundedSprite,
                14);
        }
    }

    private void AddPickupBed(
        GameObject carRoot,
        Vector2 bodySize,
        bool horizontal,
        Color bodyColor)
    {
        float lengthAxis = horizontal ? bodySize.x : bodySize.y;
        float acrossAxis = horizontal ? bodySize.y : bodySize.x;
        const float bedLength = 0.34f;
        const float bedOffset = -0.24f;
        float bedAcross = acrossAxis * 0.68f;
        CreateChildSprite(
            carRoot,
            "Thùng bán tải",
            OrientedPosition(horizontal, lengthAxis * bedOffset, 0f, -0.02f),
            OrientedSize(horizontal, lengthAxis * bedLength, bedAcross),
            Color.Lerp(bodyColor, new Color(0.07f, 0.14f, 0.17f), 0.56f),
            roundedSprite,
            11);

        for (int side = -1; side <= 1; side += 2)
        {
            CreateChildSprite(
                carRoot,
                "Gờ thùng bán tải",
                OrientedPosition(
                    horizontal,
                    lengthAxis * bedOffset,
                    side * bedAcross * 0.42f,
                    -0.03f),
                OrientedSize(horizontal, lengthAxis * bedLength * 0.84f, 0.035f),
                Color.Lerp(bodyColor, Color.white, 0.40f),
                roundedSprite,
                12);
        }
    }

    private void AddRoofRails(GameObject carRoot, Vector2 bodySize, bool horizontal)
    {
        float lengthAxis = horizontal ? bodySize.x : bodySize.y;
        float acrossAxis = horizontal ? bodySize.y : bodySize.x;
        for (int side = -1; side <= 1; side += 2)
        {
            CreateChildSprite(
                carRoot,
                "Thanh nóc SUV",
                OrientedPosition(horizontal, 0f, side * acrossAxis * 0.39f, -0.025f),
                OrientedSize(horizontal, lengthAxis * 0.52f, 0.025f),
                new Color(0.08f, 0.15f, 0.17f, 0.68f),
                roundedSprite,
                14);
        }
    }

    private void AddBodyHighlights(
        GameObject carRoot,
        Vector2 bodySize,
        bool horizontal,
        string vehicleType)
    {
        Vector2 stripeSize = horizontal
            ? new Vector2(bodySize.x * 0.78f, 0.025f)
            : new Vector2(0.025f, bodySize.y * 0.78f);
        Vector3 stripePosition = horizontal
            ? new Vector3(0f, bodySize.y * 0.39f, -0.015f)
            : new Vector3(-bodySize.x * 0.39f, 0f, -0.015f);
        CreateChildSprite(
            carRoot,
            vehicleType == "boxtruck" ? "Nẹp thùng xe tải" : "Nẹp thân xe",
            stripePosition,
            stripeSize,
            new Color(1f, 1f, 1f, 0.42f),
            roundedSprite,
            12);
    }

    private static string ResolveVehicleType(PrototypeVehicleState vehicle)
    {
        if (!string.IsNullOrWhiteSpace(vehicle.vehicleType))
        {
            return vehicle.vehicleType.Trim().ToLowerInvariant();
        }

        if (vehicle.length >= 3)
        {
            return "van";
        }

        return vehicle.isTarget ? "sedan" : "compact";
    }

    private static Vector2 GetVisualBodySize(
        PrototypeVehicleState vehicle,
        string vehicleType)
    {
        Vector2 size = VehicleSize(vehicle);
        float acrossScale = 1f;
        switch (vehicleType)
        {
            case "compact": acrossScale = 0.92f; break;
            case "hatchback": acrossScale = 0.94f; break;
            case "sedan": acrossScale = 0.98f; break;
            case "coupe": acrossScale = 0.88f; break;
            case "suv": acrossScale = 1.06f; break;
            case "pickup": acrossScale = 1.10f; break;
            case "van": acrossScale = 1.08f; break;
            case "boxtruck": acrossScale = 1.09f; break;
            case "minibus": acrossScale = 1.10f; break;
        }

        if (vehicle.horizontal)
        {
            size.y *= acrossScale;
        }
        else
        {
            size.x *= acrossScale;
        }

        return size;
    }

    private static Vector2 OrientedSize(bool horizontal, float length, float across)
    {
        return horizontal
            ? new Vector2(length, across)
            : new Vector2(across, length);
    }

    private static Vector3 OrientedPosition(
        bool horizontal,
        float along,
        float across,
        float z = 0f)
    {
        return horizontal
            ? new Vector3(along, across, z)
            : new Vector3(across, along, z);
    }

    private void AddLights(GameObject carRoot, Vector2 bodySize, bool horizontal)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 frontPosition = horizontal
                ? new Vector3(bodySize.x * 0.45f, side * bodySize.y * 0.22f, -0.025f)
                : new Vector3(side * bodySize.x * 0.22f, bodySize.y * 0.45f, -0.025f);
            Vector2 lightSize = horizontal
                ? new Vector2(0.08f, 0.12f)
                : new Vector2(0.12f, 0.08f);
            CreateChildSprite(
                carRoot,
                "Đèn pha",
                frontPosition,
                lightSize,
                new Color(1f, 0.91f, 0.59f),
                roundedSprite,
                14);

            Vector3 rearPosition = horizontal
                ? new Vector3(-bodySize.x * 0.45f, side * bodySize.y * 0.22f, -0.025f)
                : new Vector3(side * bodySize.x * 0.22f, -bodySize.y * 0.45f, -0.025f);
            CreateChildSprite(
                carRoot,
                "Đèn hậu",
                rearPosition,
                lightSize * 0.82f,
                new Color(0.91f, 0.30f, 0.26f),
                roundedSprite,
                14);
        }
    }

    private GameObject CreateSpriteRect(
        string objectName,
        Vector3 position,
        Vector2 size,
        Color color,
        Sprite sprite,
        int sortingOrder)
    {
        GameObject rectangle = new GameObject(objectName);
        rectangle.transform.SetParent(transform, false);
        rectangle.transform.position = position;
        rectangle.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer renderer = rectangle.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return rectangle;
    }

    private static void CreateChildSprite(
        GameObject parent,
        string objectName,
        Vector3 localPosition,
        Vector2 size,
        Color color,
        Sprite sprite,
        int sortingOrder)
    {
        GameObject part = new GameObject(objectName);
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
    }

    private void CreateRotatedRect(
        string objectName,
        Vector3 position,
        Vector2 size,
        Color color,
        float angle,
        Sprite sprite,
        int sortingOrder)
    {
        GameObject line = CreateSpriteRect(
            objectName,
            position,
            size,
            color,
            sprite,
            sortingOrder);
        line.transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private static Vector2 VehicleSize(PrototypeVehicleState vehicle)
    {
        return vehicle.horizontal
            ? new Vector2(vehicle.length * CellSize - 0.10f, 0.78f)
            : new Vector2(0.78f, vehicle.length * CellSize - 0.10f);
    }

    private static Color ParseColor(string colorHex)
    {
        if (ColorUtility.TryParseHtmlString(colorHex, out Color color))
        {
            return color;
        }

        return new Color(0.90f, 0.28f, 0.22f);
    }

    private void EnsureSprites()
    {
        if (squareSprite != null)
        {
            return;
        }

        squareSprite = CreateSprite("Garage square", CreateSolidTexture(8));
        roundedSprite = CreateSprite("Soft rounded tile", CreateRoundedTexture(64));
        circleSprite = CreateSprite("Soft circle", CreateCircleTexture(64));
        backdropSprite = CreateSprite("Garage backdrop", CreateBackdropTexture(128));
    }

    private Texture2D CreateSolidTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Garage pixel surface";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = Color.white;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        generatedTextures.Add(texture);
        return texture;
    }

    private Texture2D CreateRoundedTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Garage rounded surface";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        float radius = 0.20f;
        float halfExtent = 0.94f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                float py = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                float qx = px - (halfExtent - radius);
                float qy = py - (halfExtent - radius);
                float outsideX = Mathf.Max(qx, 0f);
                float outsideY = Mathf.Max(qy, 0f);
                float distance = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) +
                    Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float alpha = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.Clamp01(0.5f - distance * size * 0.5f));
                float shade = 0.93f + (y / (float)size) * 0.07f;
                pixels[y * size + x] = new Color(shade, shade, shade, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        generatedTextures.Add(texture);
        return texture;
    }

    private Texture2D CreateCircleTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Garage soft circle";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.Clamp01((1f - distance) * size * 0.5f));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        generatedTextures.Add(texture);
        return texture;
    }

    private Texture2D CreateBackdropTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Garage radial ambience";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color center = new Color(0.23f, 0.33f, 0.36f);
        Color edge = new Color(0.07f, 0.12f, 0.15f);
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - size * 0.5f) / (size * 0.72f);
                float dy = (y + 0.5f - size * 0.5f) / (size * 0.72f);
                float distance = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float vignette = Mathf.SmoothStep(0f, 1f, distance);
                float noise = (Mathf.PerlinNoise(x * 0.13f, y * 0.13f) - 0.5f) * 0.018f;
                Color color = Color.Lerp(center, edge, vignette);
                color += new Color(noise, noise, noise, 0f);
                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        generatedTextures.Add(texture);
        return texture;
    }

    private Sprite CreateSprite(string spriteName, Texture2D texture)
    {
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            texture.width);
        sprite.name = spriteName;
        generatedSprites.Add(sprite);
        return sprite;
    }

    private void ClearVisuals()
    {
        vehicleObjects.Clear();

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }

    private void OnDestroy()
    {
        foreach (Sprite sprite in generatedSprites)
        {
            if (sprite != null)
            {
                Destroy(sprite);
            }
        }

        foreach (Texture2D texture in generatedTextures)
        {
            if (texture != null)
            {
                Destroy(texture);
            }
        }
    }
}
