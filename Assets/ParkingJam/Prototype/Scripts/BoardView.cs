using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public sealed partial class BoardView : MonoBehaviour
{
    public const float CellSize = 1f;
    private const float ParkingStripeWidth = 0.054f;

    [Header("Bãi xe đồ chơi 2.5D")]
    [SerializeField] private Sprite parkingAlley;
    [SerializeField] private Sprite heroRed;
    [SerializeField] private Sprite compactGreen;
    [SerializeField] private Sprite coupePurple;
    [SerializeField] private Sprite taxiYellow;
    [SerializeField] private Sprite truckOrange;
    [SerializeField] private Sprite busJade;

    public Sprite GetMenuCar(bool hero) => hero ? heroRed : compactGreen;

    private readonly Dictionary<string, GameObject> vehicleObjects =
        new Dictionary<string, GameObject>();
    private readonly List<Texture2D> generatedTextures =
        new List<Texture2D>();
    private readonly List<Sprite> generatedSprites =
        new List<Sprite>();

    private Sprite squareSprite;
    private Sprite roundedSprite;
    private Sprite paintStripeSprite;
    private Sprite circleSprite;
    private Sprite backdropSprite;
    private Sprite matPrintSprite;
    private Transform backdrop;
    private SpriteRenderer matPrint;
    private Sprite asphaltSprite;
    private Sprite redTargetCarSprite;
    private int asphaltTextureWidth;
    private int asphaltTextureHeight;
    private int boardWidth;
    private int boardHeight;
    private float targetHeading;

    public void Build(
        LevelData level,
        IList<VehicleState> vehicles)
    {
        ClearVisuals();
        EnsureSprites();

        boardWidth = level.width;
        boardHeight = level.height;
        Vector2 direction = ExitDirection(level.ExitEdge);
        targetHeading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        CreateBackdrop();
        if (!BuildParkingAlley(level))
        {
            EnsureAsphaltSprite();
            BuildToyLotSurface();
            BuildToyLotScenery();
            BuildParkingMarkings();
            BuildToyExit(level);
        }
        BuildObstacles(level.obstacles);

        for (int i = 0; i < vehicles.Count; i++)
        {
            CreateVehicle(vehicles[i], level.levelId == 3);
        }
    }

    public int HitTest(Vector2 worldPoint, IList<VehicleState> vehicles)
    {
        for (int i = vehicles.Count - 1; i >= 0; i--)
        {
            VehicleState vehicle = vehicles[i];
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

    public void RenderVehicle(VehicleState vehicle)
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

    public static Vector2 ExitDirection(ExitSide side)
    {
        switch (side)
        {
            case ExitSide.Left: return Vector2.left;
            case ExitSide.Top: return Vector2.up;
            case ExitSide.Bottom: return Vector2.down;
            default: return Vector2.right;
        }
    }

    public Vector3 ExitCenter(LevelData level)
    {
        Vector2 outward = ExitDirection(level.ExitEdge);
        Vector3 cell = outward.x != 0f
            ? CellCenter(outward.x > 0f ? boardWidth - 1 : 0, level.exitRow)
            : CellCenter(level.exitRow, outward.y > 0f ? 0 : boardHeight - 1);
        return cell + (Vector3)(outward * (CellSize * 0.5f));
    }

    public Vector3 VehicleCenter(VehicleState vehicle)
    {
        float column = vehicle.column +
            (vehicle.horizontal ? (vehicle.length - 1) * 0.5f : 0f);
        float row = vehicle.row +
            (vehicle.horizontal ? 0f : (vehicle.length - 1) * 0.5f);

        float x = column - (boardWidth - 1) * 0.5f;
        float y = (boardHeight - 1) * 0.5f - row;
        return new Vector3(x * CellSize, y * CellSize, 0f);
    }

    private void BuildToyLotSurface()
    {
        GameObject surface = new GameObject("Đế công viên");
        surface.transform.SetParent(transform, false);
        Vector2 boardSize = new Vector2(boardWidth, boardHeight);

        CreateChildSprite(surface, "Bóng đế", new Vector3(0.06f, -0.17f, 0f),
            boardSize + Vector2.one * 1.15f, new Color32(76, 67, 137, 53), roundedSprite, -30);
        CreateChildSprite(surface, "Thành đế tím", new Vector3(0f, -0.095f, 0f),
            boardSize + Vector2.one * 1.06f, new Color32(166, 149, 206, 255), roundedSprite, -29);
        CreateChildSprite(surface, "Vỉa hè màu kem", Vector3.zero,
            boardSize + Vector2.one * 1.06f, new Color32(255, 239, 204, 255), roundedSprite, -28);
        CreateChildSprite(surface, "Bó vỉa xanh bạc hà", Vector3.zero,
            boardSize + Vector2.one * 0.48f, new Color32(137, 211, 195, 255), roundedSprite, -27);
        Vector2 roadSize = boardSize + Vector2.one * 0.08f;
        roadSize.y /= asphaltSprite.bounds.size.y;
        CreateChildSprite(surface, "Mặt đường xanh tím", Vector3.zero,
            roadSize, Color.white, asphaltSprite, -26);

        Color pinkPaver = new Color32(244, 176, 188, 255);
        Color violetPaver = new Color32(183, 170, 229, 255);
        for (int column = 0; column < boardWidth; column++)
        {
            float x = CellCenter(column, 0).x;
            float curbY = boardHeight * 0.5f + 0.24f;
            Color paver = column % 2 == 0 ? pinkPaver : violetPaver;
            Vector2 paverSize = new Vector2(0.38f, 0.14f);
            CreateChildSprite(surface, "Gạch màu mép trên " + (column + 1),
                new Vector3(x, curbY, 0f), paverSize, paver, roundedSprite, -25);
            CreateChildSprite(surface, "Gạch màu mép dưới " + (column + 1),
                new Vector3(x, -curbY, 0f), paverSize, paver, roundedSprite, -25);
        }
    }

    private void BuildParkingMarkings()
    {
        GameObject markings = new GameObject("Vạch ô đỗ");
        markings.transform.SetParent(transform, false);
        Color paint = new Color32(255, 249, 226, 255);
        Vector2 shortStripe = new Vector2(0.74f, ParkingStripeWidth);
        for (int row = 0; row < boardHeight; row++)
        {
            Color marker = row % 2 == 0
                ? new Color32(157, 228, 214, 255)
                : new Color32(243, 182, 205, 255);
            for (int column = 0; column < boardWidth; column++)
            {
                Vector3 position = CellCenter(column, row);
                string bay = $"Ô {row + 1}-{column + 1}";
                CreateChildSprite(markings, bay + " • vạch ngang",
                    position + new Vector3(0f, 0.425f, 0f),
                    new Vector2(0.88f, ParkingStripeWidth), paint, paintStripeSprite, -20);
                CreateChildSprite(markings, bay + " • cạnh trái",
                    position + new Vector3(-0.42f, 0.075f, 0f),
                    shortStripe, paint, paintStripeSprite, -20, 90f);
                CreateChildSprite(markings, bay + " • cạnh phải",
                    position + new Vector3(0.42f, 0.075f, 0f),
                    shortStripe, paint, paintStripeSprite, -20, 90f);
                CreateChildSprite(markings, bay + " • dấu màu",
                    position + new Vector3(0f, -0.355f, 0f),
                    new Vector2(0.18f, 0.062f), marker, roundedSprite, -19);
            }
        }
    }

    private void BuildObstacles(ObstacleData[] obstacles)
    {
        obstacleFeedback.Clear();
        if (obstacles == null)
        {
            return;
        }

        foreach (ObstacleData obstacle in obstacles)
        {
            if (obstacle == null)
            {
                continue;
            }

            var post = new GameObject("Trụ cố định " + obstacle.id);
            post.transform.SetParent(transform, false);
            post.transform.position = CellCenter(obstacle.column, obstacle.row);
            if (Application.isPlaying)
            {
                obstacleFeedback[new Vector2Int(obstacle.column, obstacle.row)] =
                    post.AddComponent<BoardObstacleFeedback>();
            }
            CreateChildSprite(post,
                "Bóng trụ " + obstacle.id,
                new Vector3(0.04f, -0.08f, 0f),
                new Vector2(0.88f, 0.88f),
                new Color32(63, 49, 104, 77),
                circleSprite,
                3);
            CreateChildSprite(post,
                "Đế trụ " + obstacle.id,
                Vector3.zero,
                new Vector2(0.82f, 0.82f),
                new Color32(64, 70, 83, 255),
                circleSprite,
                4);
            CreateChildSprite(post,
                "Trụ bê tông " + obstacle.id,
                new Vector3(0f, 0.025f, 0f),
                new Vector2(0.69f, 0.69f),
                new Color32(119, 132, 139, 255),
                circleSprite,
                5);
            CreateChildSprite(post,
                "Mặt trụ " + obstacle.id,
                new Vector3(-0.02f, 0.07f, 0f),
                new Vector2(0.48f, 0.48f),
                new Color32(179, 190, 191, 255),
                circleSprite,
                6);
            CreateChildSprite(post,
                "Vệt sáng trụ " + obstacle.id,
                new Vector3(-0.11f, 0.17f, 0f),
                new Vector2(0.16f, 0.08f),
                new Color(1f, 1f, 1f, 0.58f),
                circleSprite,
                7);
            CreateChildSprite(post,
                "Tâm trụ " + obstacle.id,
                new Vector3(0.02f, -0.03f, 0f),
                new Vector2(0.10f, 0.10f),
                new Color32(99, 113, 122, 255),
                circleSprite,
                7);
        }
    }

    private void CreateBackdrop()
    {
        backdrop = CreateSpriteRect("Thảm công viên", Vector3.forward,
            Vector2.one, Color.white, backdropSprite, -100).transform;
        matPrint = CreateChildSprite(gameObject, "Hoa in trên thảm", Vector3.forward,
            2.4f * Vector2.one, Color.white, matPrintSprite, -99);
        matPrint.drawMode = SpriteDrawMode.Tiled;
        matPrint.tileMode = SpriteTileMode.Continuous;
        FitBackdrop(Camera.main);
    }

    public void FitBackdrop(Camera camera)
    {
        if (backdrop == null || matPrint == null) return;
        bool hasCamera = camera != null && camera.orthographic;
        float height = hasCamera ? 2f * camera.orthographicSize : 2f * Mathf.Max(boardWidth, boardHeight);
        Vector2 size = new Vector2(height * (hasCamera ? camera.aspect : 1f), height) + Vector2.one * 0.1f;
        Vector2 center = hasCamera ? (Vector2)camera.transform.position : Vector2.zero;
        backdrop.position = new Vector3(center.x, center.y, 1f);
        backdrop.localScale = new Vector3(size.x, size.y, 1f);
        matPrint.transform.position = backdrop.position;
        matPrint.size = size / matPrint.transform.localScale.x;
    }

    private void CreateRealisticTargetCar(
        GameObject carRoot,
        VehicleState vehicle,
        Vector2 bodySize,
        int sortingOrder)
    {
        GameObject illustration = new GameObject("Hình minh họa xe đỏ");
        illustration.transform.SetParent(carRoot.transform, false);
        illustration.transform.localPosition = new Vector3(0f, 0f, -0.02f);

        Vector2 spriteSize = redTargetCarSprite.bounds.size;
        illustration.transform.localRotation = Quaternion.Euler(0f, 0f, targetHeading - 90f);
        if (vehicle.horizontal)
        {
            illustration.transform.localScale = new Vector3(
                bodySize.y / spriteSize.x,
                bodySize.x / spriteSize.y,
                1f);
        }
        else
        {
            illustration.transform.localScale = new Vector3(
                bodySize.x / spriteSize.x,
                bodySize.y / spriteSize.y,
                1f);
        }

        SpriteRenderer renderer = illustration.AddComponent<SpriteRenderer>();
        renderer.sprite = redTargetCarSprite;
        renderer.color = Color.white;
        renderer.sortingOrder = sortingOrder;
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

    private static SpriteRenderer CreateChildSprite(
        GameObject parent,
        string objectName,
        Vector3 localPosition,
        Vector2 size,
        Color color,
        Sprite sprite,
        int sortingOrder,
        float rotation = 0f)
    {
        GameObject part = new GameObject(objectName);
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = new Vector3(size.x, size.y, 1f);
        if (rotation != 0f)
        {
            part.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
        }

        SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private static Vector2 VehicleSize(VehicleState vehicle)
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
        if (heroRed == null && redTargetCarSprite == null)
        {
            redTargetCarSprite = Resources.Load<Sprite>(
                "ParkingJam/Art/RedCarTopDown");
        }

        if (squareSprite != null)
        {
            return;
        }

        squareSprite = CreateSprite("Garage square", CreateSolidTexture(8));
        roundedSprite = CreateSprite("Soft rounded tile", CreateRoundedTexture(128));
        paintStripeSprite = CreateSprite("Soft paint stripe", CreatePaintStripeTexture(64));
        circleSprite = CreateSprite("Soft circle", CreateCircleTexture(128));
        backdropSprite = CreateSprite("Garage backdrop", CreateBackdropTexture(128));
        matPrintSprite = CreateSprite("Meadow print", CreateMatPrintTexture(128));
    }

    private void EnsureAsphaltSprite()
    {
        int textureWidth = Mathf.Max(64, boardWidth * 64);
        int textureHeight = Mathf.Max(64, boardHeight * 64);
        if (asphaltSprite != null &&
            asphaltTextureWidth == textureWidth &&
            asphaltTextureHeight == textureHeight)
        {
            return;
        }

        if (asphaltSprite != null)
        {
            Texture2D oldTexture = asphaltSprite.texture;
            generatedSprites.Remove(asphaltSprite);
            generatedTextures.Remove(oldTexture);
            DestroyGeneratedObject(asphaltSprite);
            DestroyGeneratedObject(oldTexture);
        }

        Texture2D texture = CreateAsphaltTexture(textureWidth, textureHeight);
        // Keep the sprite's base size at one unit; CreateSpriteRect scales it to the board.
        asphaltSprite = CreateSprite("Parking lot asphalt", texture);
        asphaltTextureWidth = textureWidth;
        asphaltTextureHeight = textureHeight;
    }

    private Texture2D CreateAsphaltTexture(int width, int height)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
        texture.name = "Fine asphalt aggregate";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;

        Color bottom = new Color32(91, 100, 138, 255);
        Color top = new Color32(111, 124, 160, 255);
        Vector2 surfaceSize = new Vector2(boardWidth + 0.08f, boardHeight + 0.08f);
        Vector2 halfSize = surfaceSize * 0.5f;
        const float radius = 0.14f;
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) / height;
            Color asphalt = Color.Lerp(bottom, top, v);
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;
                float px = Mathf.Abs((u - 0.5f) * surfaceSize.x);
                float py = Mathf.Abs((v - 0.5f) * surfaceSize.y);
                float qx = px - (halfSize.x - radius);
                float qy = py - (halfSize.y - radius);
                float distance = new Vector2(Mathf.Max(0f, qx), Mathf.Max(0f, qy)).magnitude +
                    Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float alpha = Mathf.Clamp01(0.5f - distance / 0.035f);
                float shade = (Mathf.PerlinNoise((x + 5f) * 0.17f, (y + 47f) * 0.17f) -
                    0.5f) * 0.025f;
                pixels[y * width + x] = new Color(
                    asphalt.r + shade, asphalt.g + shade, asphalt.b + shade, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        generatedTextures.Add(texture);
        return texture;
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
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = "Garage rounded surface";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;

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
                    Mathf.Clamp01(0.5f - distance / 0.042f));
                float shade = 0.93f + (y / (float)size) * 0.07f;
                pixels[y * size + x] = new Color(shade, shade, shade, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        generatedTextures.Add(texture);
        return texture;
    }

    private Texture2D CreatePaintStripeTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = "Garage paint stripe";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;

        // A wider fade across the stripe preserves partial coverage at small screen sizes.
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float across = Mathf.Abs(2f * y / (size - 1) - 1f);
            float edgeAlpha = Mathf.SmoothStep(0f, 1f, (1f - across) / 0.42f);
            for (int x = 0; x < size; x++)
            {
                float along = Mathf.Abs(2f * x / (size - 1) - 1f);
                float endAlpha = Mathf.SmoothStep(0f, 1f, (1f - along) / 0.11f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, edgeAlpha * endAlpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        generatedTextures.Add(texture);
        return texture;
    }

    private Texture2D CreateCircleTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = "Garage soft circle";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;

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
                    Mathf.Clamp01((1f - distance) / 0.055f));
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

        Color sun = new Color32(242, 244, 182, 255);
        Color mint = new Color32(174, 227, 196, 255);
        Color lagoon = new Color32(143, 210, 207, 255);
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                Color baseColor = Color.Lerp(lagoon, mint, 0.4f * (1f - u) + 0.6f * v);
                float sunlight = Vector2.Distance(new Vector2(u, v), new Vector2(0.22f, 1.02f));
                pixels[y * size + x] = Color.Lerp(baseColor, sun, 1f - Mathf.SmoothStep(0f, 1f, sunlight));
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        generatedTextures.Add(texture);
        return texture;
    }

    private Texture2D CreateMatPrintTexture(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "Meadow flower print", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 uv = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                Vector2 petal = uv - new Vector2(0.28f, 0.32f);
                petal = new Vector2(Mathf.Abs(petal.x), Mathf.Abs(petal.y));
                float flower = Mathf.Min((petal - new Vector2(0.045f, 0f)).magnitude,
                    (petal - new Vector2(0f, 0.045f)).magnitude) - 0.032f;
                float dot = Vector2.Distance(uv, new Vector2(0.76f, 0.78f)) - 0.027f;
                float coverage = Mathf.Clamp01(0.5f - size * Mathf.Min(flower, dot));
                pixels[y * size + x] = new Color32(255, 255, 225, (byte)(coverage * 63f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        generatedTextures.Add(texture);
        return texture;
    }

    private Sprite CreateSprite(string spriteName, Texture2D texture)
    {
        return CreateSprite(spriteName, texture, texture.width);
    }

    private Sprite CreateSprite(
        string spriteName,
        Texture2D texture,
        float pixelsPerUnit)
    {
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            pixelsPerUnit,
            0,
            SpriteMeshType.FullRect);
        sprite.name = spriteName;
        generatedSprites.Add(sprite);
        return sprite;
    }

    private void ClearVisuals()
    {
        vehicleObjects.Clear();

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying)
            {
                child.SetActive(false);
                Destroy(child);
            }
            else
            {
                DestroyImmediate(child);
            }
        }
    }

#if UNITY_EDITOR
    public void PersistGeneratedSprites(string assetFolder)
    {
        if (string.IsNullOrWhiteSpace(assetFolder) || !assetFolder.StartsWith("Assets/"))
        {
            Debug.LogError("Preview sprite folder must be inside Assets/.");
            return;
        }

        Directory.CreateDirectory(assetFolder);
        Dictionary<Texture2D, Sprite> persistentSprites =
            new Dictionary<Texture2D, Sprite>();

        for (int i = 0; i < generatedTextures.Count; i++)
        {
            Texture2D texture = generatedTextures[i];
            if (texture == null)
            {
                continue;
            }

            string fileName = MakeSafeAssetName(texture.name) + ".png";
            string assetPath = assetFolder.TrimEnd('/') + "/" + fileName;
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                continue;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = texture.width;
            importer.filterMode = texture.filterMode;
            importer.wrapMode = texture.wrapMode;
            importer.mipmapEnabled = texture.mipmapCount > 1;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            Sprite spriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (spriteAsset != null)
            {
                persistentSprites[texture] = spriteAsset;
            }
        }

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer renderer in renderers)
        {
            PersistAlleySlice(renderer, assetFolder);
            if (renderer.sprite != null &&
                persistentSprites.TryGetValue(renderer.sprite.texture, out Sprite spriteAsset))
            {
                renderer.sprite = spriteAsset;
                EditorUtility.SetDirty(renderer);
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    private static string MakeSafeAssetName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Generated Sprite";
        }

        char[] invalidCharacters = Path.GetInvalidFileNameChars();
        foreach (char invalidCharacter in invalidCharacters)
        {
            value = value.Replace(invalidCharacter, '_');
        }

        return value.Replace(' ', '_');
    }
#endif

    private void OnDestroy()
    {
        foreach (Sprite sprite in generatedSprites)
        {
            if (sprite != null)
            {
                DestroyGeneratedObject(sprite);
            }
        }

        foreach (Texture2D texture in generatedTextures)
        {
            if (texture != null)
            {
                DestroyGeneratedObject(texture);
            }
        }
    }

    private static void DestroyGeneratedObject(Object objectToDestroy)
    {
        if (Application.isPlaying)
        {
            Destroy(objectToDestroy);
        }
        else
        {
            DestroyImmediate(objectToDestroy);
        }
    }
}
