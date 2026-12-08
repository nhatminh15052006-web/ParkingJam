using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class ParkingJam
{
    // Hit testing and drawing share these keys, including the two targets for the current level.
    private static class ButtonActions
    {
        public static readonly string[] Levels = Numbered("select-level:", LevelCount, 1);
        public static readonly string[] Offers = Numbered("shop:offer:", Math.Max(ItemOffers.Length, CoinOffers.Length), 0);
        public static readonly string[] Win = { "win:retry", "win:levels", "win:next" };

        private static string[] Numbered(string prefix, int count, int first)
        {
            var keys = new string[count];
            for (int i = 0; i < count; i++)
                keys[i] = prefix + (first + i);
            return keys;
        }
    }

    private const float PressDuration = 0.06f;
    private const float ReboundDuration = 0.18f;
    private string feedbackButtonAction;
    private bool feedbackHeld;
    private double feedbackStarted;
    private float releasedDepth;

    private void ClearButtonFeedback()
    {
        feedbackButtonAction = null;
        feedbackHeld = false;
    }

    private void UpdateButtonFeedback()
    {
        var pointer = Pointer.current;
        if (pointer == null || !pointer.press.isPressed)
        {
            if (pointer == null || feedbackHeld || Time.unscaledTimeAsDouble - feedbackStarted >= ReboundDuration)
                ClearButtonFeedback();
            return;
        }

        string action = pressedUiAction;
        if (string.IsNullOrEmpty(action) || action == UiBackground ||
            action == "settings:music" || action == "settings:effects" ||
            action != GetUiAction(pointer.position.ReadValue()))
        {
            ClearButtonFeedback();
            return;
        }

        if (!feedbackHeld || feedbackButtonAction != action)
        {
            feedbackButtonAction = action;
            feedbackHeld = true;
            feedbackStarted = Time.unscaledTimeAsDouble;
        }
    }

    private void ActivatePressedButton(Vector2 screenPoint)
    {
        string action = pressedUiAction;
        if (string.IsNullOrEmpty(action) || action == UiBackground || action != GetUiAction(screenPoint))
        {
            ClearButtonFeedback();
            return;
        }

        releasedDepth = feedbackHeld ? HeldDepth() : 0.65f;
        ExecuteUiAction(action);

        // Only rebound if this control is still on the interactive screen after its action.
        if (GetUiAction(screenPoint) != action)
        {
            ClearButtonFeedback();
            return;
        }
        feedbackButtonAction = action;
        feedbackHeld = false;
        feedbackStarted = Time.unscaledTimeAsDouble;
    }

    private float HeldDepth()
    {
        float elapsed = (float)(Time.unscaledTimeAsDouble - feedbackStarted);
        return Mathf.SmoothStep(0.65f, 1f, elapsed / PressDuration);
    }

    private Rect ButtonFeedbackRect(Rect rect, string action)
    {
        if (feedbackButtonAction != action)
            return rect;

        float depth;
        if (feedbackHeld)
            depth = HeldDepth();
        else
        {
            float t = (float)((Time.unscaledTimeAsDouble - feedbackStarted) / ReboundDuration);
            depth = t < 0.5f
                ? Mathf.SmoothStep(releasedDepth, -0.20f, t * 2f)
                : Mathf.SmoothStep(-0.20f, 0f, (t - 0.5f) * 2f);
        }
        Vector2 center = rect.center;
        center.y += Mathf.Clamp(rect.height * 0.08f, 3f, 7f) * depth;
        Vector2 size = rect.size * (1f - 0.08f * depth);
        return new Rect(center - size * 0.5f, size);
    }
}
