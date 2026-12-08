using UnityEngine;

public sealed partial class ParkingJam
{
    private struct AudioSettingsLayout
    {
        public Rect panel, music, effects, done;
    }

    private GUIStyle audioPercentStyle;
    private GUIStyle audioDoneStyle;

    private static AudioSettingsLayout GetAudioSettingsLayout()
    {
        Rect safe = SafeUiFrame();
        float width = Mathf.Min(620f, safe.width - 40f);
        const float height = 466f;
        Rect panel = new Rect(safe.center.x - width * 0.5f, safe.center.y - height * 0.5f, width, height);
        float left = panel.x + 22f;
        return new AudioSettingsLayout
        {
            panel = panel,
            music = new Rect(left, panel.y + 82f, width - 44f, 130f),
            effects = new Rect(left, panel.y + 224f, width - 44f, 130f),
            done = new Rect(panel.center.x - 113f, panel.yMax - 93f, 226f, 74f)
        };
    }

    private static Rect AudioSliderHitRect(Rect row)
    {
        return Rect.MinMaxRect(row.x + 4f, row.y + 48f, row.xMax - 4f, row.yMax - 3f);
    }

    private static Rect AudioSliderTrack(Rect row)
    {
        return new Rect(row.x + 35f, row.y + 79f, row.width - 70f, 18f);
    }

    private string GetAudioSettingsAction(Vector2 guiPoint)
    {
        var layout = GetAudioSettingsLayout();
        if (layout.done.Contains(guiPoint))
            return "settings:close";
        if (AudioSliderHitRect(layout.music).Contains(guiPoint))
            return "settings:music";
        if (AudioSliderHitRect(layout.effects).Contains(guiPoint))
            return "settings:effects";
        return UiBackground;
    }

    private float GetAudioSliderValue(string action, Vector2 guiPoint)
    {
        var layout = GetAudioSettingsLayout();
        Rect track = AudioSliderTrack(action == "settings:music" ? layout.music : layout.effects);
        return Mathf.InverseLerp(track.xMin, track.xMax, guiPoint.x);
    }

    private void DrawAudioSettings(float viewWidth, float viewHeight)
    {
        if (audioPercentStyle == null)
        {
            audioPercentStyle = CreateUiTextStyle(28, UiInk, TextAnchor.MiddleRight);
            audioDoneStyle = CreateUiTextStyle(29, Color.white, TextAnchor.MiddleCenter);
        }
        var layout = GetAudioSettingsLayout();
        Rect panel = layout.panel;
        DrawUiPanel(new Rect(0f, 0f, viewWidth, viewHeight), new Color32(24, 49, 53, 165), 0f);
        DrawToyPlate(panel, UiSurface, new Color32(188, 151, 83, 255), 31f, 7f);
        DrawUiLabel(new Rect(panel.x + 12f, panel.y + 12f, panel.width - 24f, 61f),
            "Âm lượng", winTitleStyle);

        DrawAudioSlider(layout.music, "Nhạc nền", musicVolume, ToyIcon.Music,
            new Color32(225, 244, 231, 255), UiAccent);
        DrawAudioSlider(layout.effects, "Hiệu ứng", effectsVolume, ToyIcon.Speaker,
            new Color32(255, 234, 210, 255), new Color32(174, 88, 47, 255));

        Rect done = ButtonFeedbackRect(layout.done, "settings:close");
        DrawUiBox(done, null, selectedButtonStyle, interactive: true);
        DrawUiLabel(done, "Xong", audioDoneStyle);
    }

    private void DrawAudioSlider(Rect row, string label, float value, ToyIcon icon, Color tint, Color accent)
    {
        DrawUiPanel(row, tint, 21f);
        DrawToyIcon(new Rect(row.x + 19f, row.y + 9f, 46f, 42f), icon);
        DrawUiLabel(new Rect(row.x + 77f, row.y + 6f, row.width - 202f, 49f), label, metricValueStyle);
        DrawUiLabel(new Rect(row.xMax - 110f, row.y + 6f, 88f, 49f),
            Mathf.RoundToInt(value * 100f) + "%", audioPercentStyle);

        Rect track = AudioSliderTrack(row);
        DrawUiPanel(track, Color.Lerp(tint, UiInk, 0.28f), track.height * 0.5f);
        float knobX = Mathf.Lerp(track.xMin, track.xMax, value);
        if (knobX > track.xMin + 1f)
            DrawUiPanel(new Rect(track.x, track.y, knobX - track.x, track.height), accent, track.height * 0.5f);
        DrawToyPlate(new Rect(knobX - 22f, track.center.y - 22f, 44f, 44f), Color.white, accent, 22f, 4f);
        DrawUiPanel(new Rect(knobX - 5f, track.center.y - 7f, 10f, 10f), accent, 5f);
    }

    private void DrawSettingsButton(Rect rect)
    {
        rect = ButtonFeedbackRect(rect, "settings:open");
        DrawUiBox(rect, null, buttonStyle, interactive: true);
        float size = Mathf.Min(rect.width, rect.height) * 0.67f;
        DrawToyIcon(new Rect(rect.center.x - size * 0.5f, rect.center.y - size * 0.5f - 1f, size, size),
            ToyIcon.Settings);
    }
}