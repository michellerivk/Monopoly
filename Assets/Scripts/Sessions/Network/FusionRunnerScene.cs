using Fusion;
using UnityEngine;

[DisallowMultipleComponent]
internal sealed class FusionRunnerScene : MonoBehaviour
{
    [SerializeField] private NetworkRunner runner;
    [SerializeField] private NetworkSceneManagerDefault sceneManager;

    public NetworkRunner Runner => runner;
    public NetworkSceneManagerDefault SceneManager => sceneManager;
}
