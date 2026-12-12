using UnityEditor;
using UnityEngine;
using System.Linq;

public static class JinWooStage5DetailSetup
{
    [MenuItem("DungeonBlade/Jin-Woo/Stage 5 - Create Face & Hair Detail")]
    static void CreateDetails()
    {
        var selected = Selection.activeGameObject;
        if (!selected) { EditorUtility.DisplayDialog("Stage 5", "Выдели корневой объект Джин-У в Hierarchy.", "OK"); return; }
        var prefab = AssetDatabase.FindAssets("JinWoo_FaceHair_Detail_Stage5 t:Model").FirstOrDefault();
        if (string.IsNullOrEmpty(prefab)) { EditorUtility.DisplayDialog("Stage 5", "Сначала импортируй OBJ из папки Characters/JinWoo/Stage5_Detail.", "OK"); return; }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(prefab));
        var existing = selected.transform.Find("Stage5_FaceHair_Detail");
        if (existing) Object.DestroyImmediate(existing.gameObject);
        var detail = (GameObject)PrefabUtility.InstantiatePrefab(model);
        detail.name = "Stage5_FaceHair_Detail";
        detail.transform.SetParent(selected.transform, false);
        detail.transform.localPosition = Vector3.zero;
        detail.transform.localRotation = Quaternion.identity;
        detail.transform.localScale = Vector3.one;
        Undo.RegisterCreatedObjectUndo(detail, "Create Jin-Woo Stage 5 detail");
        EditorUtility.DisplayDialog("Stage 5", "Дополнительные пряди и тонкие детали лица добавлены. Проверь совпадение масштаба и ориентации с базовой моделью.", "OK");
    }
}
