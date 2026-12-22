using System;
using GameControls;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PropertyAuctionView : MonoBehaviour, IPropertyAuctionView
{
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text propertyName;
    [SerializeField] private Image propertyStripe;
    [SerializeField] private TMP_Text propertyDetails;
    [SerializeField] private TMP_Text highestBid;
    [SerializeField] private TMP_Text bidder;
    [SerializeField] private TMP_Text cash;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_InputField bidAmount;
    [SerializeField] private Button bidButton;
    [SerializeField] private Button withdrawButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private ControlStateSO controls;

    public event Action BidRequested;
    public event Action WithdrawRequested;
    public event Action ContinueRequested;
    public event Action BidAmountChanged;

    public string BidText => bidAmount.text;

    private void Awake()
    {
        if (title == null || propertyName == null || propertyStripe == null || propertyDetails == null ||
            highestBid == null || bidder == null || cash == null || status == null || bidAmount == null ||
            bidButton == null || withdrawButton == null || continueButton == null || controls == null)
        {
            throw new InvalidOperationException($"{name}'s auction view references are incomplete.");
        }

        bidButton.onClick.AddListener(NotifyBidRequested);
        withdrawButton.onClick.AddListener(NotifyWithdrawRequested);
        continueButton.onClick.AddListener(NotifyContinueRequested);
        bidAmount.onValueChanged.AddListener(NotifyBidAmountChanged);
    }

    private void OnDestroy()
    {
        if (bidButton != null) bidButton.onClick.RemoveListener(NotifyBidRequested);
        if (withdrawButton != null) withdrawButton.onClick.RemoveListener(NotifyWithdrawRequested);
        if (continueButton != null) continueButton.onClick.RemoveListener(NotifyContinueRequested);
        if (bidAmount != null) bidAmount.onValueChanged.RemoveListener(NotifyBidAmountChanged);
    }

    public void SetBidText(string text) => bidAmount.SetTextWithoutNotify(text);

    public void Render(PropertyAuctionModel model)
    {
        if (model == null) throw new ArgumentNullException(nameof(model));
        title.text = model.Title;
        propertyName.richText = false;
        propertyName.text = model.PropertyName;
        propertyStripe.color = model.PropertyColor;
        propertyDetails.text = model.PropertyDetails;
        highestBid.richText = false;
        highestBid.text = model.HighestBid;
        bidder.richText = false;
        bidder.text = model.Bidder;
        cash.text = model.Cash;
        status.richText = false;
        status.text = model.Status;
        bidButton.interactable = model.CanBid;
        withdrawButton.interactable = model.CanWithdraw;
        bidAmount.interactable = model.CanWithdraw;
        bidAmount.gameObject.SetActive(!model.ShowResult);
        bidButton.gameObject.SetActive(!model.ShowResult);
        withdrawButton.gameObject.SetActive(!model.ShowResult);
        continueButton.gameObject.SetActive(model.ShowResult);
    }

    public void SetVisible(bool visible)
    {
        bool wasVisible = gameObject.activeSelf;
        gameObject.SetActive(visible);
        // With a keyboard, the bid can be typed at once.
        if (visible && !wasVisible && !controls.UsesController) bidAmount.ActivateInputField();
    }

    private void NotifyBidRequested()
    {
        if (isActiveAndEnabled && bidButton.gameObject.activeSelf && bidButton.interactable) BidRequested?.Invoke();
    }

    private void NotifyWithdrawRequested()
    {
        if (isActiveAndEnabled && withdrawButton.gameObject.activeSelf && withdrawButton.interactable) WithdrawRequested?.Invoke();
    }

    private void NotifyContinueRequested()
    {
        if (isActiveAndEnabled && continueButton.gameObject.activeSelf && continueButton.interactable) ContinueRequested?.Invoke();
    }

    private void NotifyBidAmountChanged(string text) => BidAmountChanged?.Invoke();
}
