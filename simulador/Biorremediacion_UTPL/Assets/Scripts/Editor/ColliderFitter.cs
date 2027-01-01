using UnityEditor;
using UnityEngine;

// Herramienta del editor: ajusta el Box Collider de los objetos seleccionados al tamaño de su modelo.
// Unity lo ajusta por su cuenta únicamente cuando la malla está en el mismo objeto; en los modelos de Blender está en los hijos.
// Uso: seleccionar prefabs en Project (u objetos en Hierarchy) y elegir Tools > Ajustar Box Collider al modelo.
public static class ColliderFitter
{
    private const string MenuPath = "Tools/Ajustar Box Collider al modelo";

    [MenuItem(MenuPath, true)]
    private static bool CanFit() => Selection.gameObjects.Length > 0;

    [MenuItem(MenuPath)]
    public static void FitSelection()
    {
        int fitted = 0;
        foreach (GameObject selected in Selection.gameObjects)
        {
            bool done = EditorUtility.IsPersistent(selected) ? FitPrefab(selected) : FitSceneObject(selected);
            if (done) fitted++;
        }
        Debug.Log($"Box Collider ajustado en {fitted} de {Selection.gameObjects.Length} objetos.");
    }

    private static bool FitPrefab(GameObject prefab)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        if (PrefabUtility.GetPrefabAssetType(prefab) == PrefabAssetType.Model)
        {
            Debug.LogWarning($"{prefab.name}: es el modelo .fbx y no se puede modificar. Selecciona su prefab.", prefab);
            return false;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!TryGetModelBounds(root.transform, out Bounds bounds)) return WarnWithoutMesh(prefab);

            if (!root.TryGetComponent(out BoxCollider box)) box = root.AddComponent<BoxCollider>();
            Apply(box, bounds);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved) Debug.LogWarning($"{prefab.name}: no se pudo guardar el prefab.", prefab);
            return saved;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static bool FitSceneObject(GameObject target)
    {
        if (!TryGetModelBounds(target.transform, out Bounds bounds)) return WarnWithoutMesh(target);

        if (!target.TryGetComponent(out BoxCollider box)) box = Undo.AddComponent<BoxCollider>(target);
        Undo.RecordObject(box, "Ajustar Box Collider");
        Apply(box, bounds);
        PrefabUtility.RecordPrefabInstancePropertyModifications(box);
        return true;
    }

    private static void Apply(BoxCollider box, Bounds bounds)
    {
        box.center = bounds.center;
        box.size = bounds.size;
    }

    private static bool WarnWithoutMesh(GameObject target)
    {
        Debug.LogWarning($"{target.name}: no tiene ninguna malla visible, no se ajustó.", target);
        return false;
    }

    // Caja que encierra todas las mallas activas, en el espacio local de root: así vale con cualquier giro o escala.
    private static bool TryGetModelBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        bool hasMesh = false;

        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null) continue;

            Matrix4x4 toRoot = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            foreach (Vector3 vertex in filter.sharedMesh.vertices)
            {
                Vector3 point = toRoot.MultiplyPoint3x4(vertex);
                if (hasMesh) bounds.Encapsulate(point);
                else bounds = new Bounds(point, Vector3.zero);
                hasMesh = true;
            }
        }
        return hasMesh;
    }
}
