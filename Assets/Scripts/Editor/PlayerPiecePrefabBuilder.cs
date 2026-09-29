#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class PlayerPiecePrefabBuilder
{
    private const string ModelPath = "Assets/Models/Player Pieces/Player Pawn.fbx";
    private const string PrefabFolder = "Assets/Prefabs/Player Pieces";
    private const string SetPrefabPath = PrefabFolder + "/Player Pieces Set.prefab";

    private static readonly PlayerDefinition[] Players =
    {
        new PlayerDefinition("Blue Player", "Assets/Models/Player Pieces/Blue Player.mat"),
        new PlayerDefinition("Red Player", "Assets/Models/Player Pieces/Red Player.mat"),
        new PlayerDefinition("Green Player", "Assets/Models/Player Pieces/Green Player.mat"),
        new PlayerDefinition("Yellow Player", "Assets/Models/Player Pieces/Yellow Player.mat")
    };

    [InitializeOnLoadMethod]
    private static void BuildMissingAssetsOnLoad()
    {
        EditorApplication.delayCall += EnsurePrefabsExist;
    }

    [MenuItem("Tools/Monopoly/Rebuild Player Piece Prefabs")]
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

        bool missingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SetPrefabPath) == null;
        foreach (PlayerDefinition player in Players)
        {
            missingPrefab |= AssetDatabase.LoadAssetAtPath<GameObject>(player.PrefabPath) == null;
        }

        if (missingPrefab)
        {
            BuildPrefabs();
        }
    }

    private static void BuildPrefabs()
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            Debug.LogWarning("The player-piece model is still importing. Prefabs will be generated after the next refresh.");
            EditorApplication.delayCall += EnsurePrefabsExist;
            return;
        }

        foreach (PlayerDefinition player in Players)
        {
            player.Material = AssetDatabase.LoadAssetAtPath<Material>(player.MaterialPath);
            if (player.Material == null)
            {
                Debug.LogWarning("Player-piece materials are still importing. Prefabs will be generated after the next refresh.");
                EditorApplication.delayCall += EnsurePrefabsExist;
                return;
            }
        }

        EnsurePrefabFolder();

        foreach (PlayerDefinition player in Players)
        {
            BuildPlayerPrefab(model, player);
        }

        BuildSetPrefab();
        AssetDatabase.SaveAssets();
        Debug.Log("Created blue, red, green, and yellow player-piece prefabs and the grouped player set.");
    }

    private static void BuildPlayerPrefab(GameObject model, PlayerDefinition player)
    {
        GameObject root = new GameObject(player.Name);
        GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        modelInstance.name = "Model";
        modelInstance.transform.SetParent(root.transform, false);
        modelInstance.transform.localPosition = Vector3.zero;
        modelInstance.transform.localRotation = Quaternion.identity;
        modelInstance.transform.localScale = Vector3.one;

        foreach (Renderer renderer in modelInstance.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterial = player.Material;
        }

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 0.625f, 0f);
        collider.radius = 0.292f;
        collider.height = 1.25f;
        collider.direction = 1;

        PrefabUtility.SaveAsPrefabAsset(root, player.PrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void BuildSetPrefab()
    {
        GameObject setRoot = new GameObject("Player Pieces Set");
        float[] xPositions = { -1.05f, -0.35f, 0.35f, 1.05f };

        for (int index = 0; index < Players.Length; index++)
        {
            PlayerDefinition player = Players[index];
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(player.PrefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = player.Name;
            instance.transform.SetParent(setRoot.transform, false);
            instance.transform.localPosition = new Vector3(xPositions[index], 0f, 0f);
            instance.transform.localRotation = Quaternion.identity;
        }

        PrefabUtility.SaveAsPrefabAsset(setRoot, SetPrefabPath);
        Object.DestroyImmediate(setRoot);
    }

    private static void EnsurePrefabFolder()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs", "Player Pieces");
        }
    }

    private sealed class PlayerDefinition
    {
        public string Name { get; }
        public string MaterialPath { get; }
        public string PrefabPath => PrefabFolder + "/" + Name + ".prefab";
        public Material Material { get; set; }

        public PlayerDefinition(string name, string materialPath)
        {
            Name = name;
            MaterialPath = materialPath;
        }
    }
}
#endif
