using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CardPopupView : MonoBehaviour
{
    [Header("Card Content")]
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text descriptionLabel;
    [SerializeField] private Image iconImage;

    [Header("Input")]
    [SerializeField] private Button continueButton;

    public event Action ContinueRequested;

    private void Awake()
    {
        ValidateReferences();
    }

    private void OnEnable()
    {
        continueButton.onClick.AddListener(HandleContinueClicked);
    }

    private void OnDisable()
    {
        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(HandleContinueClicked);
        }
    }

    public void Render(CardDefinitionSO card)
    {
        if (card == null)
        {
            throw new ArgumentNullException(nameof(card));
        }

        titleLabel.text = card.CardTitle;
        descriptionLabel.text = card.CardDescription;

        bool hasIcon = card.Icon != null;
        iconImage.sprite = card.Icon;
        iconImage.preserveAspect = hasIcon;
        iconImage.color = hasIcon
            ? Color.white
            : new Color(0.72f, 0.16f, 0.12f, 0.12f);
        continueButton.interactable = true;
    }

    public void SetContinueInteractable(bool isInteractable)
    {
        continueButton.interactable = isInteractable;
    }

    private void HandleContinueClicked()
    {
        ContinueRequested?.Invoke();
    }

    private void ValidateReferences()
    {
        if (titleLabel == null || descriptionLabel == null || iconImage == null ||
            continueButton == null)
        {
            throw new InvalidOperationException(
                $"{name} is missing one or more CardPopupView references.");
        }
    }
}
