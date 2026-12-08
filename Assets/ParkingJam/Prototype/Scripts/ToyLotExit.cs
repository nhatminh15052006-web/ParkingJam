using UnityEngine;

public sealed partial class BoardView
{
    private void BuildToyExit(LevelData level)
    {
        GameObject exit = new GameObject("Lối ra công viên");
        exit.transform.SetParent(transform, false);
        exit.transform.position = ExitCenter(level);
        exit.transform.localRotation = Quaternion.Euler(0f, 0f, targetHeading);

        CreateChildSprite(
            exit, "Bóng dốc", new Vector3(0.51f, -0.025f, 0f),
            new Vector2(1.34f, 1.06f), new Color32(58, 57, 105, 60), roundedSprite, -25);
        CreateChildSprite(
            exit, "Đế dốc bo tròn", new Vector3(0.49f, 0f, 0f),
            new Vector2(1.34f, 1.10f), new Color32(91, 157, 144, 255), roundedSprite, -19);
        CreateChildSprite(
            exit, "Mặt dốc màu bạc hà", new Vector3(0.49f, 0.025f, 0f),
            new Vector2(1.25f, 0.98f), new Color32(180, 242, 216, 255), roundedSprite, -18);
        CreateChildSprite(
            exit, "Làn xe ra", new Vector3(0.49f, 0f, 0f),
            new Vector2(1.19f, 0.71f), new Color32(220, 251, 230, 255), roundedSprite, -17);

        Color gateGreen = new Color32(47, 137, 115, 255);
        CreateChildSprite(
            exit, "Vạch qua cổng", new Vector3(0.07f, 0f, 0f),
            new Vector2(0.095f, 0.72f), new Color32(111, 214, 172, 255), roundedSprite, -16);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 bollard = new Vector3(0.07f, side * 0.40f, 0f);
            string suffix = side < 0 ? " dưới" : " trên";
            CreateChildSprite(
                exit, "Trụ cổng" + suffix, bollard,
                new Vector2(0.25f, 0.22f), gateGreen, roundedSprite, 0);
            CreateChildSprite(
                exit, "Mặt trụ bạc hà" + suffix, bollard + new Vector3(0f, 0.015f, 0f),
                new Vector2(0.19f, 0.16f), new Color32(151, 226, 188, 255), roundedSprite, 1);
            CreateChildSprite(
                exit, "Đèn vàng" + suffix, bollard + new Vector3(0f, 0.023f, 0f),
                new Vector2(0.103f, 0.103f), new Color32(255, 234, 157, 255), circleSprite, 2);
        }

        CreateChildSprite(
            exit, "Thân mũi tên", new Vector3(0.58f, 0f, 0f),
            new Vector2(0.60f, 0.125f), gateGreen, roundedSprite, -15);
        AddExitArrowWing(exit, 1, gateGreen);
        AddExitArrowWing(exit, -1, gateGreen);
    }

    private void AddExitArrowWing(GameObject exit, int side, Color color)
    {
        CreateChildSprite(exit,
            side < 0 ? "Mũi tên dưới" : "Mũi tên trên",
            new Vector3(0.80f, side * 0.085f, 0f),
            new Vector2(0.36f, 0.125f), color, roundedSprite, -15, -41f * side);
    }
}
