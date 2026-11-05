#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class DiceAnimationBuilder
{
    private const string DiePrefabPath = "Assets/Prefabs/Dice/Die.prefab";
    private const string PairPrefabPath = "Assets/Prefabs/Dice/Dice Pair.prefab";
    private const string GeneratedFolder = "Assets/Prefabs/Dice/Generated";
    private const string ControllerPath = GeneratedFolder + "/DieRoll.controller";
    private const string ModelPath = "Model";
    private const string FaceParameter = "Face";
    private const string RollParameter = "Roll";
    private const float Duration = 1.15f;

    // Verified from the imported FBX: +Y=1, -Z=2, -X=3, +X=4, +Z=5, -Y=6.
    private static readonly Vector3[] FaceUpRotations =
    {
        new Vector3(0f, 0f, 0f),
        new Vector3(90f, 0f, 0f),
        new Vector3(0f, 0f, -90f),
        new Vector3(0f, 0f, 90f),
        new Vector3(-90f, 0f, 0f),
        new Vector3(180f, 0f, 0f)
    };

    [InitializeOnLoadMethod]
    private static void BuildMissingAssetsOnLoad()
    {
        EditorApplication.delayCall += EnsureAssetsExist;
    }

    [MenuItem("Tools/Monopoly/Rebuild Dice Roll Animations")]
    public static void RebuildAnimations()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before rebuilding the dice animations.");
            return;
        }

        EnsureGeneratedFolder();

        AnimationClip[] clips = new AnimationClip[6];
        for (int face = 1; face <= 6; face++)
        {
            clips[face - 1] = CreateOrUpdateClip(face);
        }

        AnimatorController controller = CreateOrUpdateController(clips);
        ConfigureDiePrefab(controller);
        ConfigurePairPrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Created six controlled dice-roll animations and configured the dice prefabs.");
    }

    private static void EnsureAssetsExist()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureAssetsExist;
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) == null)
        {
            RebuildAnimations();
        }
    }

    private static AnimationClip CreateOrUpdateClip(int face)
    {
        string path = $"{GeneratedFolder}/Roll_{face}.anim";
        AnimationClip generatedClip = BuildClip(face);
        AnimationClip existingClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

        if (existingClip == null)
        {
            AssetDatabase.CreateAsset(generatedClip, path);
            return generatedClip;
        }

        EditorUtility.CopySerialized(generatedClip, existingClip);
        UnityEngine.Object.DestroyImmediate(generatedClip);
        EditorUtility.SetDirty(existingClip);
        return existingClip;
    }

    private static AnimationClip BuildClip(int face)
    {
        AnimationClip clip = new AnimationClip
        {
            name = $"Roll_{face}",
            frameRate = 60f,
            wrapMode = WrapMode.Once
        };

        float[] times = { 0f, 0.16f, 0.34f, 0.52f, 0.68f, 0.74f, 0.82f, 0.90f, 1.00f, Duration };
        Vector3[] positions =
        {
            new Vector3(-0.55f, 1.35f, -0.85f),
            new Vector3(-0.38f, 1.95f, -0.60f),
            new Vector3(-0.12f, 2.20f, -0.30f),
            new Vector3(0.15f, 1.65f, -0.08f),
            new Vector3(0.25f, 0.35f, 0.03f),
            new Vector3(0.22f, 0f, 0.04f),
            new Vector3(0.12f, 0.25f, 0.02f),
            new Vector3(0.06f, 0f, 0f),
            new Vector3(0.02f, 0.08f, 0f),
            Vector3.zero
        };

        Vector3 finalRotation = FaceUpRotations[face - 1] + Vector3.one * 720f;
        Vector3[] rotations =
        {
            Vector3.zero,
            new Vector3(110f, 75f, 55f),
            new Vector3(235f, 205f, 150f),
            new Vector3(390f, 350f, 285f),
            new Vector3(545f, 505f, 425f),
            new Vector3(590f, 555f, 475f),
            new Vector3(650f, 620f, 540f),
            finalRotation - new Vector3(48f, 36f, 42f),
            finalRotation - new Vector3(14f, 10f, 12f),
            finalRotation
        };

        SetVectorCurves(clip, "m_LocalPosition", times, positions, false);
        SetVectorCurves(clip, "localEulerAnglesRaw", times, rotations, true);

        AnimationUtility.SetAnimationEvents(clip, new[]
        {
            new AnimationEvent
            {
                time = Duration,
                functionName = nameof(DieView.OnRollAnimationFinished)
            }
        });

        return clip;
    }

    private static void SetVectorCurves(
        AnimationClip clip,
        string propertyPrefix,
        float[] times,
        Vector3[] values,
        bool linear)
    {
        SetCurve(clip, propertyPrefix + ".x", times, values, value => value.x, linear);
        SetCurve(clip, propertyPrefix + ".y", times, values, value => value.y, linear);
        SetCurve(clip, propertyPrefix + ".z", times, values, value => value.z, linear);
    }

    private static void SetCurve(
        AnimationClip clip,
        string propertyName,
        float[] times,
        Vector3[] values,
        Func<Vector3, float> selector,
        bool linear)
    {
        Keyframe[] keys = new Keyframe[times.Length];
        for (int index = 0; index < times.Length; index++)
        {
            keys[index] = new Keyframe(times[index], selector(values[index]));
        }

        AnimationCurve curve = new AnimationCurve(keys);
        for (int index = 0; index < keys.Length; index++)
        {
            AnimationUtility.SetKeyLeftTangentMode(
                curve,
                index,
                linear ? AnimationUtility.TangentMode.Linear : AnimationUtility.TangentMode.Auto);
            AnimationUtility.SetKeyRightTangentMode(
                curve,
                index,
                linear ? AnimationUtility.TangentMode.Linear : AnimationUtility.TangentMode.Auto);
        }

        EditorCurveBinding binding = EditorCurveBinding.FloatCurve(ModelPath, typeof(Transform), propertyName);
        AnimationUtility.SetEditorCurve(clip, binding, curve);
    }

    private static AnimatorController CreateOrUpdateController(AnimationClip[] clips)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        while (controller.parameters.Length > 0)
        {
            controller.RemoveParameter(0);
        }

        controller.AddParameter(FaceParameter, AnimatorControllerParameterType.Int);
        controller.AddParameter(RollParameter, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState childState in stateMachine.states)
        {
            stateMachine.RemoveState(childState.state);
        }

        foreach (AnimatorStateTransition transition in stateMachine.anyStateTransitions)
        {
            stateMachine.RemoveAnyStateTransition(transition);
        }

        AnimatorState readyState = stateMachine.AddState("Ready", new Vector3(250f, 40f));
        stateMachine.defaultState = readyState;

        for (int face = 1; face <= 6; face++)
        {
            AnimatorState rollState = stateMachine.AddState(
                $"Roll_{face}",
                new Vector3(500f, 40f + (face - 1) * 65f));
            rollState.motion = clips[face - 1];
            rollState.writeDefaultValues = true;

            AnimatorStateTransition transition = stateMachine.AddAnyStateTransition(rollState);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = 0.06f;
            transition.canTransitionToSelf = true;
            transition.AddCondition(AnimatorConditionMode.If, 0f, RollParameter);
            transition.AddCondition(AnimatorConditionMode.Equals, face, FaceParameter);
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void ConfigureDiePrefab(AnimatorController controller)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(DiePrefabPath);
        try
        {
            Animator animator = root.GetComponent<Animator>();
            if (animator == null)
            {
                animator = root.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            Rigidbody rigidbody = root.GetComponent<Rigidbody>();
            if (rigidbody == null)
            {
                rigidbody = root.AddComponent<Rigidbody>();
            }

            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;

            DieView dieView = root.GetComponent<DieView>();
            if (dieView == null)
            {
                dieView = root.AddComponent<DieView>();
            }

            SerializedObject serializedView = new SerializedObject(dieView);
            serializedView.FindProperty("animator").objectReferenceValue = animator;
            serializedView.FindProperty("dieRigidbody").objectReferenceValue = rigidbody;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, DiePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigurePairPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PairPrefabPath);
        try
        {
            DieView[] dieViews = root.GetComponentsInChildren<DieView>(true);
            if (dieViews.Length != 2)
            {
                throw new InvalidOperationException(
                    $"The Dice Pair prefab must contain exactly two DieView components, but found {dieViews.Length}.");
            }

            Array.Sort(dieViews, (left, right) => string.CompareOrdinal(left.name, right.name));
            foreach (DieView dieView in dieViews)
            {
                dieView.transform.localRotation = Quaternion.identity;
            }

            DicePairView pairView = root.GetComponent<DicePairView>();
            if (pairView == null)
            {
                pairView = root.AddComponent<DicePairView>();
            }

            SerializedObject serializedPair = new SerializedObject(pairView);
            serializedPair.FindProperty("dieA").objectReferenceValue = dieViews[0];
            serializedPair.FindProperty("dieB").objectReferenceValue = dieViews[1];
            serializedPair.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PairPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void EnsureGeneratedFolder()
    {
        if (!AssetDatabase.IsValidFolder(GeneratedFolder))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs/Dice", "Generated");
        }
    }
}
#endif
