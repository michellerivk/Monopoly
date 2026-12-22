using UnityEngine;

[DisallowMultipleComponent]
public sealed class WindowCloser : MonoBehaviour
{
    public void Close()
    {
        gameObject.SetActive(false);
    }
}
