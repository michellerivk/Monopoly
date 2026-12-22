using TMPro;
using UnityEngine;

public sealed class GameMessageView : MonoBehaviour, IGameMessageView
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI messageText;

    public void Show(string message)
    {
        messageText.text = message;
        canvasGroup.alpha = 1f;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void SetAlpha(float alpha)
    {
        canvasGroup.alpha = alpha;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
