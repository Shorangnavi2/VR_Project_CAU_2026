using UnityEditor;
using UnityEngine;

public static class ScaleSelectedObjectsByFactor
{
    private const float ScaleFactor = 0.75f;

    [MenuItem("Tools/Transform/Scale Selected by 0.1x")]
    private static void ScaleSelected()
    {
        Transform[] selectedTransforms = Selection.transforms;
        if (selectedTransforms == null || selectedTransforms.Length == 0)
        {
            Debug.LogWarning("먼저 Hierarchy나 Scene 뷰에서 오브젝트를 선택하세요.");
            return;
        }

        Undo.RecordObjects(selectedTransforms, "Scale Selected Objects by 0.1x");

        foreach (Transform t in selectedTransforms)
        {
            t.position *= ScaleFactor;
            t.localScale *= ScaleFactor;
            EditorUtility.SetDirty(t);
        }
    }

    [MenuItem("Tools/Transform/Scale Selected by 0.1x", true)]
    private static bool ValidateScaleSelected()
    {
        return Selection.transforms != null && Selection.transforms.Length > 0;
    }
}