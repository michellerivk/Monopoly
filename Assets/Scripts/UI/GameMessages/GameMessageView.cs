using TMPro;
using UnityEngine;

public sealed class GameMessageView : MonoBehaviour, IGameMessageView
{
    private CanvasGroup canvasGroup;
    private TextMeshProUGUI messageText;

    public void Initialize(CanvasGroup group, TextMeshProUGUI label)
    {
        canvasGroup = group;
        messageText = label;
    }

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
