using System.Collections.Generic;
using UnityEngine;

public sealed partial class BoardView
{
    private readonly Dictionary<Vector2Int, BoardObstacleFeedback> obstacleFeedback =
        new Dictionary<Vector2Int, BoardObstacleFeedback>();

    public void ShowBlockedObstacle(VehicleState vehicle, int allowedDelta, int requestedDelta, LevelData level)
    {
        if (level.obstacles == null || requestedDelta == allowedDelta)
        {
            return;
        }

        // The first blocked cell is immediately beyond the car at its last legal position.
        int direction = requestedDelta > 0 ? 1 : -1;
        int leadingCell = allowedDelta + (direction > 0 ? vehicle.length : -1);
        Vector2Int axis = vehicle.horizontal ? Vector2Int.right : Vector2Int.up;
        Vector2Int cell = new Vector2Int(vehicle.column, vehicle.row) + axis * leadingCell;
        if (obstacleFeedback.TryGetValue(cell, out BoardObstacleFeedback post))
        {
            post.Bump(vehicle.horizontal ? Vector3.right * direction : Vector3.down * direction);
        }
    }
}

public sealed class BoardObstacleFeedback : MonoBehaviour
{
    private const float Duration = 0.24f;
    private Vector3 restPosition;
    private Vector3 impact;
    private float elapsed;

    private void Awake()
    {
        restPosition = transform.localPosition;
        enabled = false;
    }

    public void Bump(Vector3 direction)
    {
        impact = direction * (0.075f * BoardView.CellSize);
        elapsed = 0f;
        transform.localPosition = restPosition + impact;
        enabled = true;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float phase = Mathf.Clamp01(elapsed / Duration);
        float offset = (1f - phase) * Mathf.Cos(phase * 4f * Mathf.PI);
        transform.localPosition = restPosition + impact * offset;
        if (phase >= 1f)
        {
            enabled = false;
        }
    }
}
