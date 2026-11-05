#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class DicePrefabBuilder
{
    private const string ModelPath = "Assets/Models/Dice/Dice.fbx";
    private const string BodyMaterialPath = "Assets/Models/Dice/Dice Body.mat";
    private const string PipMaterialPath = "Assets/Models/Dice/Dice Pips.mat";
    private const string PrefabFolder = "Assets/Prefabs/Dice";
    private const string DiePrefabPath = PrefabFolder + "/Die.prefab";
    private const string PairPrefabPath = PrefabFolder + "/Dice Pair.prefab";

    [InitializeOnLoadMethod]
    private static void BuildMissingAssetsOnLoad()
    {
        EditorApplication.delayCall += EnsurePrefabsExist;
    }

    [MenuItem("Tools/Monopoly/Rebuild Dice Prefabs")]
    public static void RebuildPrefabs()
    {
        BuildPrefabs();
    }

    private static void EnsurePrefabsExist()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsurePrefabsExist;
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(DiePrefabPath) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(PairPrefabPath) == null)
        {
            BuildPrefabs();
        }
    }

    private static void BuildPrefabs()
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Material bodyMaterial = AssetDatabase.LoadAssetAtPath<Material>(BodyMaterialPath);
        Material pipMaterial = AssetDatabase.LoadAssetAtPath<Material>(PipMaterialPath);

        if (model == null || bodyMaterial == null || pipMaterial == null)
        {
            Debug.LogWarning("Dice assets are still importing. Prefabs will be generated after the next refresh.");
            EditorApplication.delayCall += EnsurePrefabsExist;
            return;
        }

        EnsurePrefabFolder();

        GameObject dieRoot = new GameObject("Die");
        GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        modelInstance.name = "Model";
        modelInstance.transform.SetParent(dieRoot.transform, false);
        modelInstance.transform.localPosition = Vector3.zero;
        modelInstance.transform.localRotation = Quaternion.identity;
        modelInstance.transform.localScale = Vector3.one;

        foreach (Renderer renderer in modelInstance.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterial = renderer.name.Contains("Pips") ? pipMaterial : bodyMaterial;
        }

        BoxCollider collider = dieRoot.AddComponent<BoxCollider>();
        collider.center = Vector3.zero;
        collider.size = Vector3.one * 0.98f;

        Rigidbody rigidbody = dieRoot.AddComponent<Rigidbody>();
        rigidbody.mass = 0.15f;
        rigidbody.linearDamping = 0.05f;
        rigidbody.angularDamping = 0.05f;
        rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rigidbody.maxAngularVelocity = 50f;
        rigidbody.useGravity = false;
        rigidbody.isKinematic = true;

        PrefabUtility.SaveAsPrefabAsset(dieRoot, DiePrefabPath);
        Object.DestroyImmediate(dieRoot);

        GameObject diePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DiePrefabPath);
        GameObject pairRoot = new GameObject("Dice Pair");

        GameObject firstDie = (GameObject)PrefabUtility.InstantiatePrefab(diePrefab);
        firstDie.name = "Die A";
        firstDie.transform.SetParent(pairRoot.transform, false);
        firstDie.transform.localPosition = new Vector3(-0.62f, 0f, 0f);
        firstDie.transform.localRotation = Quaternion.Euler(12f, 24f, 8f);

        GameObject secondDie = (GameObject)PrefabUtility.InstantiatePrefab(diePrefab);
        secondDie.name = "Die B";
        secondDie.transform.SetParent(pairRoot.transform, false);
        secondDie.transform.localPosition = new Vector3(0.62f, 0f, 0f);
        secondDie.transform.localRotation = Quaternion.Euler(-8f, -28f, 16f);

        PrefabUtility.SaveAsPrefabAsset(pairRoot, PairPrefabPath);
        Object.DestroyImmediate(pairRoot);

        AssetDatabase.SaveAssets();
        DiceAnimationBuilder.RebuildAnimations();
        Debug.Log("Created animation-ready Die and Dice Pair prefabs.");
    }

    private static void EnsurePrefabFolder()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs", "Dice");
        }
    }
}
#endif
