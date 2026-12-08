using UnityEngine;

public sealed partial class BoardView
{
    private static readonly Color GardenShadow = new Color32(70, 88, 124, 51);
    private static readonly Color PlanterRim = new Color32(255, 244, 212, 255);
    private static readonly Color GrassMint = new Color32(158, 220, 167, 255);
    private static readonly Color LeafGreen = new Color32(57, 157, 110, 255);
    private static readonly Color LeafMint = new Color32(115, 203, 139, 255);
    private static readonly Color LeafLight = new Color32(174, 237, 156, 255);
    private static readonly Color PetalPink = new Color32(250, 134, 172, 255);
    private static readonly Color PetalLilac = new Color32(180, 156, 240, 255);
    private static readonly Color PetalCream = new Color32(255, 228, 133, 255);

    private void BuildToyLotScenery()
    {
        GameObject gardens = new GameObject("Tiểu cảnh công viên");
        gardens.transform.SetParent(transform, false);

        float halfWidth = boardWidth * CellSize * 0.5f;
        float halfHeight = boardHeight * CellSize * 0.5f;

        GameObject treeBed = CreateToyPlanter(gardens, "Vườn cây phía trên",
            new Vector2(-halfWidth + 0.89f, halfHeight + 0.52f), new Vector2(1.55f, 0.57f));
        AddToyShrub(treeBed, "Cây tròn lớn", new Vector2(-0.41f, 0.01f), 0.44f);
        AddToyShrub(treeBed, "Cây tròn nhỏ", new Vector2(-0.08f, -0.04f), 0.31f);
        AddToyFlower(treeBed, "Hoa hồng", new Vector2(0.25f, 0.07f), PetalPink);
        AddToyFlower(treeBed, "Hoa vàng", new Vector2(0.47f, -0.07f), PetalCream);

        GameObject flowerBed = CreateToyPlanter(gardens, "Vườn hoa phía trên",
            new Vector2(halfWidth - 0.81f, halfHeight + 0.52f), new Vector2(1.34f, 0.57f));
        AddToyFlower(flowerBed, "Hoa tím", new Vector2(-0.40f, 0.06f), PetalLilac);
        AddToyFlower(flowerBed, "Hoa hồng", new Vector2(-0.16f, -0.07f), PetalPink);
        AddToyShrub(flowerBed, "Bụi cây", new Vector2(0.30f, 0.02f), 0.35f);

        GameObject sideBed = CreateToyPlanter(gardens, "Vườn cây bên trái",
            new Vector2(-halfWidth - 0.52f, 0.04f), new Vector2(0.56f, 1.51f));
        AddToyShrub(sideBed, "Tán cây phía trên", new Vector2(-0.01f, 0.36f), 0.44f);
        AddToyShrub(sideBed, "Tán cây phía dưới", new Vector2(0.02f, -0.30f), 0.34f);
        AddToyFlower(sideBed, "Hoa vàng", new Vector2(0.04f, 0.01f), PetalCream);

        GameObject benchBed = CreateToyPlanter(gardens, "Góc ghế nghỉ",
            new Vector2(-halfWidth + 1.02f, -halfHeight - 0.52f), new Vector2(1.71f, 0.57f));
        AddToyBench(benchBed, new Vector2(0.10f, 0.02f));
        AddToyFlower(benchBed, "Hoa tím", new Vector2(-0.54f, 0.04f), PetalLilac);
        AddToyFlower(benchBed, "Hoa hồng", new Vector2(0.62f, -0.03f), PetalPink);
    }

    private GameObject CreateToyPlanter(GameObject parent, string label, Vector2 position, Vector2 size)
    {
        GameObject planter = new GameObject(label);
        planter.transform.SetParent(parent.transform, false);
        planter.transform.position = position;
        CreateChildSprite(planter, "Bóng bồn cây", new Vector3(0.018f, -0.041f),
            size + new Vector2(0.025f, 0.025f), GardenShadow, roundedSprite, -17);
        CreateChildSprite(planter, "Viền bồn màu kem", Vector3.zero, size,
            PlanterRim, roundedSprite, -16);
        CreateChildSprite(planter, "Thảm cỏ bạc hà", new Vector3(0f, 0.011f),
            size - new Vector2(0.087f, 0.087f), GrassMint, roundedSprite, -15);
        return planter;
    }

    private void AddToyShrub(GameObject parent, string label, Vector2 center, float size)
    {
        GameObject shrub = new GameObject(label);
        shrub.transform.SetParent(parent.transform, false);
        shrub.transform.localPosition = center;
        CreateChildSprite(shrub, "Bóng tán cây", new Vector3(0.023f, -0.035f),
            new Vector2(size, size * 0.82f), GardenShadow, circleSprite, -14);
        CreateChildSprite(shrub, "Tán cây ngoài", Vector3.zero,
            new Vector2(size, size * 0.88f), LeafGreen, circleSprite, -13);
        CreateChildSprite(shrub, "Tán cây sáng", new Vector3(-size * 0.065f, size * 0.067f),
            new Vector2(size * 0.79f, size * 0.71f), LeafMint, circleSprite, -12);
        CreateChildSprite(shrub, "Điểm sáng tán cây", new Vector3(-size * 0.18f, size * 0.21f),
            new Vector2(size * 0.36f, size * 0.22f), LeafLight, circleSprite, -11);
    }

    private void AddToyFlower(GameObject parent, string label, Vector2 center, Color petals)
    {
        GameObject flower = new GameObject(label);
        flower.transform.SetParent(parent.transform, false);
        flower.transform.localPosition = center;

        for (int petal = 0; petal < 5; petal++)
        {
            float angle = petal * (Mathf.PI * 2f / 5f);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.048f;
            CreateChildSprite(flower, "Cánh hoa " + (petal + 1), offset, new Vector2(0.089f, 0.089f),
                petals, circleSprite, -12);
        }

        CreateChildSprite(flower, "Nhụy hoa", Vector3.zero, new Vector2(0.071f, 0.071f),
            new Color32(255, 250, 218, 255), circleSprite, -11);
    }

    private void AddToyBench(GameObject parent, Vector2 center)
    {
        GameObject bench = new GameObject("Ghế băng màu đào");
        bench.transform.SetParent(parent.transform, false);
        bench.transform.localPosition = center;
        CreateChildSprite(bench, "Bóng ghế", new Vector3(0.013f, -0.026f),
            new Vector2(0.65f, 0.24f), GardenShadow, roundedSprite, -14);
        CreateChildSprite(bench, "Thân ghế", Vector3.zero, new Vector2(0.63f, 0.23f),
            new Color32(185, 111, 77, 255), roundedSprite, -13);
        CreateChildSprite(bench, "Mặt ghế", new Vector3(0f, 0.025f), new Vector2(0.57f, 0.12f),
            new Color32(255, 173, 122, 255), roundedSprite, -12);
        CreateChildSprite(bench, "Tựa lưng", new Vector3(0f, 0.087f), new Vector2(0.61f, 0.076f),
            new Color32(255, 206, 148, 255), roundedSprite, -11);
    }
}
