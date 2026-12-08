using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class BoardView
{
    private static readonly Color32[] ConfettiColors =
    {
        new Color32(255, 205, 71, 255), new Color32(247, 125, 159, 255),
        new Color32(116, 224, 188, 255), new Color32(152, 173, 255, 255)
    };

    public void CelebrateLevel(int levelNumber, IList<VehicleState> vehicles)
    {
        if (!Application.isPlaying)
        {
            return;
        }
        if (levelNumber == 8)
        {
            for (int i = 0; i < vehicles.Count; i++)
            {
                VehicleState vehicle = vehicles[i];
                if (!vehicleObjects.TryGetValue(vehicle.id, out GameObject car))
                    continue;

                // Move the illustration only. The car root stays on its solved grid square.
                Transform art = new GameObject("Xe rời chỗ").transform;
                art.SetParent(car.transform, false);
                for (int child = car.transform.childCount - 2; child >= 0; child--)
                    car.transform.GetChild(child).SetParent(art, false);

                Vector3 direction = vehicle.horizontal ? Vector3.right : Vector3.up;
                StartCoroutine(DepartAfterWin(art, direction, i * 0.17f));
            }
        }
        else if (levelNumber == 1 || levelNumber == 10)
        {
            var burst = new GameObject("Pháo giấy");
            burst.transform.SetParent(transform, false);
            StartCoroutine(ThrowConfetti(burst, levelNumber == 10 ? 32 : 20));
        }
    }

    private static IEnumerator DepartAfterWin(Transform art, Vector3 direction, float delay)
    {
        const float duration = 0.55f;
        for (float time = -delay; time < duration; time += Time.unscaledDeltaTime)
        {
            if (art == null || !art.gameObject.activeInHierarchy)
                yield break;
            float progress = Mathf.Clamp01(time / duration);
            art.localPosition = direction * (0.7f * progress * progress);
            art.localScale = Vector3.one * (1f - Mathf.SmoothStep(0f, 1f, progress));
            yield return null;
        }
        if (art != null)
            art.gameObject.SetActive(false);
    }

    private IEnumerator ThrowConfetti(GameObject burst, int count)
    {
        const float duration = 1.4f;
        var pieces = new SpriteRenderer[count];
        var velocities = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float inwardSpeed = 0.5f + (i * 7 % 19) * 0.1f;
            velocities[i] = new Vector2(-side * inwardSpeed, 3f + (i * 5 % 17) * 0.15f);
            pieces[i] = CreateChildSprite(burst, "Giấy màu", Vector3.zero,
                new Vector2(0.11f, 0.21f), ConfettiColors[i % ConfettiColors.Length], roundedSprite, 30);
        }

        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            // Rebuild deactivates the previous board children before their deferred destruction.
            if (burst == null || !burst.activeInHierarchy)
                yield break;
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector2 start = new Vector2(side * (boardWidth * 0.5f + 0.15f), -boardHeight * 0.30f);
                Transform piece = pieces[i].transform;
                piece.localPosition = start + velocities[i] * time + Vector2.down * (3.5f * time * time);
                piece.localRotation = Quaternion.Euler(0f, 0f, i * 37f + side * 215f * time);
                Color color = ConfettiColors[i % ConfettiColors.Length];
                color.a = Mathf.Clamp01((duration - time) / 0.35f);
                pieces[i].color = color;
            }
            yield return null;
        }
        if (burst != null)
            Destroy(burst);
    }
}
