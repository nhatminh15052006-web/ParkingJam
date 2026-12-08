using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ParkingJamScenePreviewBuilder
{
    private const string PreviewSpriteFolder =
        "Assets/ParkingJam/Prototype/Generated/ScenePreview";

    [MenuItem("Clear The Lot/Build Scene Preview")]
    public static void BuildScenePreview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before building the Scene preview.");
            return;
        }

        ParkingJam controller = Object.FindAnyObjectByType<ParkingJam>();
        if (controller == null)
        {
            Debug.LogError("No ParkingJam component was found in the active scene.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(controller.gameObject, "Build Clear The Lot Scene Preview");
        controller.RebuildScenePreview(1);

        BoardView boardView = controller.GetComponentInChildren<BoardView>();
        if (boardView == null)
        {
            Debug.LogError("The gameplay board preview could not be built.");
            return;
        }

        boardView.PersistGeneratedSprites(PreviewSpriteFolder);
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(controller.gameObject.scene);

        AlignSceneViewToGameCamera(Camera.main);
        Debug.Log("Clear The Lot Scene preview was rebuilt and saved. All gameplay sprites are visible in the Hierarchy.");
    }

    private static void AlignSceneViewToGameCamera(Camera gameCamera)
    {
        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null || gameCamera == null || !gameCamera.orthographic)
        {
            return;
        }

        sceneView.orthographic = true;
        Vector3 focus = gameCamera.transform.position;
        focus.z = 0f;
        sceneView.LookAt(
            focus,
            gameCamera.transform.rotation,
            gameCamera.orthographicSize,
            true);
        sceneView.Repaint();
    }
}
