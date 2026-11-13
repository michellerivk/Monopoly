using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class JailChoiceView : MonoBehaviour, IJailChoiceView
{
    [SerializeField] private TMP_Text playerName;
    [SerializeField] private TMP_Text summary;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text payLabel;
    [SerializeField] private TMP_Text cardLabel;
    [SerializeField] private Button payButton;
    [SerializeField] private Button rollButton;
    [SerializeField] private Button useCardButton;

    public event Action PayRequested;
    public event Action RollRequested;
    public event Action UseCardRequested;

    private void Awake()
    {
        if (playerName == null || summary == null || status == null ||
            payLabel == null || cardLabel == null || payButton == null ||
            rollButton == null || useCardButton == null)
        {
            throw new InvalidOperationException($"{name}'s jail-choice view references are incomplete.");
        }

        payButton.onClick.AddListener(NotifyPayRequested);
        rollButton.onClick.AddListener(NotifyRollRequested);
        useCardButton.onClick.AddListener(NotifyUseCardRequested);
    }

    private void OnDestroy()
    {
        if (payButton != null) payButton.onClick.RemoveListener(NotifyPayRequested);
        if (rollButton != null) rollButton.onClick.RemoveListener(NotifyRollRequested);
        if (useCardButton != null) useCardButton.onClick.RemoveListener(NotifyUseCardRequested);
    }

    public void Render(JailChoiceModel model)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        playerName.richText = false;
        playerName.text = model.PlayerName;
        summary.text = model.Summary;
        status.text = model.Status;
        payLabel.text = model.PayLabel;
        cardLabel.text = model.CardLabel;
        payButton.interactable = model.CanPay;
        rollButton.interactable = model.CanRoll;
        useCardButton.interactable = model.CanUseCard;
    }

    public void SetVisible(bool visible)
    {
        bool wasVisible = gameObject.activeSelf;
        gameObject.SetActive(visible);
        if (EventSystem.current == null)
        {
            return;
        }

        if (visible && !wasVisible)
        {
            EventSystem.current.SetSelectedGameObject(
                payButton.interactable ? payButton.gameObject : rollButton.gameObject);
        }
        else if (!visible && EventSystem.current.currentSelectedGameObject != null &&
                 EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void NotifyPayRequested()
    {
        if (isActiveAndEnabled && payButton.interactable) PayRequested?.Invoke();
    }

    private void NotifyRollRequested()
    {
        if (isActiveAndEnabled && rollButton.interactable) RollRequested?.Invoke();
    }

    private void NotifyUseCardRequested()
    {
        if (isActiveAndEnabled && useCardButton.interactable) UseCardRequested?.Invoke();
    }
}
