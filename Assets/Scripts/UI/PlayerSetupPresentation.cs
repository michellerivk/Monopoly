using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[Serializable]
public sealed class PawnSelectionOption
{
    [SerializeField] private string pawnId;
    [SerializeField] private string displayName;
    [SerializeField] private Color previewColor = Color.white;
    [SerializeField] private Sprite previewSprite;

    public string PawnId => pawnId;
    public string DisplayName => displayName;
    public Color PreviewColor => previewColor;
    public Sprite PreviewSprite => previewSprite;
}

public sealed class PlayerSetupPresentation : MonoBehaviour
{
    [Header("Player count")]
    [SerializeField, Min(1)] private int minimumPlayers = 2;
    [SerializeField, Min(1)] private int maximumPlayers = 4;
    [SerializeField, Min(1)] private int initialPlayerCount = 2;
    [SerializeField] private Slider playerCountSlider;
    [SerializeField] private TMP_Text playerCountLabel;

    [Header("Player rows")]
    [SerializeField] private GameObject[] playerRows;
    [SerializeField] private TMP_InputField[] playerNameFields;
    [SerializeField] private TMP_Text[] playerRowLabels;
    [SerializeField] private Image[] pawnPreviewImages;

    [Header("Pawn choices")]
    [SerializeField] private PawnSelectionOption[] pawnOptions;

    private int[] selectedPawnOptionIndices;
    private Button[] pawnSelectionButtons;
    private UnityAction[] pawnSelectionActions;
    private GameObject pawnChoiceOverlay;
    private TMP_Text pawnChoiceTitle;
    private Button[] pawnChoiceOptionButtons;
    private Image[] pawnChoiceOptionBackgrounds;
    private Image[] pawnChoiceOptionPreviews;
    private TMP_Text[] pawnChoiceOptionNames;
    private TMP_Text[] pawnChoiceOptionStatuses;
    private int editingPlayerIndex = -1;

    public int PlayerCount => playerCountSlider == null
        ? Mathf.Clamp(initialPlayerCount, minimumPlayers, maximumPlayers)
        : Mathf.RoundToInt(playerCountSlider.value);

    public IReadOnlyList<TMP_InputField> PlayerNameFields => playerNameFields;

    private void Awake()
    {
        ValidateConfiguration();
        InitializePawnSelection();
        CreatePawnChoiceDialog();
        ApplyRange(initialPlayerCount);
    }

    private void OnEnable()
    {
        playerCountSlider.onValueChanged.AddListener(HandlePlayerCountChanged);

        for (int index = 0; index < pawnSelectionButtons.Length; index++)
        {
            pawnSelectionButtons[index].onClick.AddListener(pawnSelectionActions[index]);
        }

        HandlePlayerCountChanged(playerCountSlider.value);
    }

    private void OnDisable()
    {
        if (playerCountSlider != null)
        {
            playerCountSlider.onValueChanged.RemoveListener(HandlePlayerCountChanged);
        }

        if (pawnChoiceOverlay != null)
        {
            ClosePawnChoiceDialog();
        }

        if (pawnSelectionButtons == null || pawnSelectionActions == null)
        {
            return;
        }

        for (int index = 0; index < pawnSelectionButtons.Length; index++)
        {
            if (pawnSelectionButtons[index] != null)
            {
                pawnSelectionButtons[index].onClick.RemoveListener(pawnSelectionActions[index]);
            }
        }
    }

    public string GetSelectedPawnId(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= PlayerCount)
        {
            throw new ArgumentOutOfRangeException(nameof(playerIndex));
        }

        int optionIndex = selectedPawnOptionIndices[playerIndex];
        return pawnOptions[optionIndex].PawnId;
    }

    public void ConfigurePlayerCountRange(int minimum, int maximum, int selectedPlayerCount)
    {
        if (minimum < 1 || maximum < minimum)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximum),
                $"Player count range {minimum}-{maximum} is invalid.");
        }

        minimumPlayers = minimum;
        maximumPlayers = maximum;
        initialPlayerCount = Mathf.Clamp(selectedPlayerCount, minimum, maximum);
        ApplyRange(initialPlayerCount);
    }

    private void ApplyRange(int selectedPlayerCount)
    {
        playerCountSlider.wholeNumbers = true;
        playerCountSlider.minValue = minimumPlayers;
        playerCountSlider.maxValue = maximumPlayers;
        playerCountSlider.SetValueWithoutNotify(
            Mathf.Clamp(selectedPlayerCount, minimumPlayers, maximumPlayers));
        HandlePlayerCountChanged(playerCountSlider.value);
    }

    private void HandlePlayerCountChanged(float value)
    {
        int selectedPlayerCount = Mathf.RoundToInt(value);
        playerCountLabel.text = selectedPlayerCount.ToString();

        EnsureUniqueActivePawnSelections(selectedPlayerCount);

        for (int index = 0; index < playerRows.Length; index++)
        {
            bool isActivePlayer = index < selectedPlayerCount;
            CanvasGroup rowCanvasGroup = playerRows[index].GetComponent<CanvasGroup>();

            if (rowCanvasGroup == null)
            {
                continue;
            }

            rowCanvasGroup.alpha = isActivePlayer ? 1f : 0.48f;
            rowCanvasGroup.interactable = isActivePlayer;
            rowCanvasGroup.blocksRaycasts = isActivePlayer;
        }

        RefreshAllPawnRows();
    }

    private void InitializePawnSelection()
    {
        selectedPawnOptionIndices = new int[playerRows.Length];
        pawnSelectionButtons = new Button[playerRows.Length];
        pawnSelectionActions = new UnityAction[playerRows.Length];

        for (int index = 0; index < playerRows.Length; index++)
        {
            selectedPawnOptionIndices[index] = index % pawnOptions.Length;

            TMP_Text rowLabel = playerRowLabels[index];
            rowLabel.raycastTarget = true;

            Button button = rowLabel.GetComponent<Button>();
            if (button == null)
            {
                button = rowLabel.gameObject.AddComponent<Button>();
            }

            button.targetGraphic = rowLabel;
            pawnSelectionButtons[index] = button;

            int playerIndex = index;
            pawnSelectionActions[index] = () => OpenPawnChoiceDialog(playerIndex);
        }

        EnsureUniqueActivePawnSelections(PlayerCount);
        RefreshAllPawnRows();
    }

    private void OpenPawnChoiceDialog(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= PlayerCount)
        {
            return;
        }

        editingPlayerIndex = playerIndex;
        pawnChoiceTitle.text = $"CHOOSE PLAYER {playerIndex + 1}'S PAWN";
        RefreshPawnChoiceDialog();
        pawnChoiceOverlay.SetActive(true);
        pawnChoiceOverlay.transform.SetAsLastSibling();
    }

    private void ClosePawnChoiceDialog()
    {
        editingPlayerIndex = -1;
        pawnChoiceOverlay.SetActive(false);
    }

    private void ChoosePawnOption(int optionIndex)
    {
        if (editingPlayerIndex < 0 || editingPlayerIndex >= PlayerCount ||
            optionIndex < 0 || optionIndex >= pawnOptions.Length)
        {
            return;
        }

        int currentOptionIndex = selectedPawnOptionIndices[editingPlayerIndex];
        if (currentOptionIndex == optionIndex)
        {
            ClosePawnChoiceDialog();
            return;
        }

        for (int otherPlayerIndex = 0;
             otherPlayerIndex < PlayerCount;
             otherPlayerIndex++)
        {
            if (otherPlayerIndex == editingPlayerIndex ||
                selectedPawnOptionIndices[otherPlayerIndex] != optionIndex)
            {
                continue;
            }

            selectedPawnOptionIndices[otherPlayerIndex] = currentOptionIndex;
            RefreshPawnRow(otherPlayerIndex);
            break;
        }

        selectedPawnOptionIndices[editingPlayerIndex] = optionIndex;
        RefreshPawnRow(editingPlayerIndex);
        ClosePawnChoiceDialog();
    }

    private void CreatePawnChoiceDialog()
    {
        RectTransform overlayRect = CreateRectTransform("Pawn Choice Dialog", transform);
        StretchToParent(overlayRect);
        pawnChoiceOverlay = overlayRect.gameObject;

        RectTransform backdropRect = CreateRectTransform("Backdrop", overlayRect);
        StretchToParent(backdropRect);
        Image backdropImage = backdropRect.gameObject.AddComponent<Image>();
        backdropImage.color = new Color(0.02f, 0.035f, 0.05f, 0.78f);
        Button backdropButton = backdropRect.gameObject.AddComponent<Button>();
        backdropButton.targetGraphic = backdropImage;
        backdropButton.transition = Selectable.Transition.None;
        backdropButton.onClick.AddListener(ClosePawnChoiceDialog);

        RectTransform panelRect = CreateRectTransform("Choice Panel", overlayRect);
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(720f, 500f);
        Image panelImage = panelRect.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.965f, 0.945f, 0.885f, 1f);

        RectTransform headerRect = CreateRectTransform("Header", panelRect);
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, 92f);
        Image headerImage = headerRect.gameObject.AddComponent<Image>();
        headerImage.color = new Color(0.055f, 0.42f, 0.46f, 1f);

        pawnChoiceTitle = CreateText(
            "Title",
            headerRect,
            27f,
            Color.white,
            TextAlignmentOptions.MidlineLeft);
        RectTransform titleRect = pawnChoiceTitle.rectTransform;
        StretchToParent(titleRect);
        titleRect.offsetMin = new Vector2(34f, 0f);
        titleRect.offsetMax = new Vector2(-90f, 0f);

        TMP_Text closeLabel = CreateText(
            "Close",
            headerRect,
            26f,
            Color.white,
            TextAlignmentOptions.Center);
        RectTransform closeRect = closeLabel.rectTransform;
        closeRect.anchorMin = new Vector2(1f, 0.5f);
        closeRect.anchorMax = new Vector2(1f, 0.5f);
        closeRect.pivot = new Vector2(1f, 0.5f);
        closeRect.anchoredPosition = new Vector2(-20f, 0f);
        closeRect.sizeDelta = new Vector2(58f, 58f);
        closeLabel.text = "X";
        closeLabel.raycastTarget = true;
        Button closeButton = closeLabel.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = closeLabel;
        closeButton.onClick.AddListener(ClosePawnChoiceDialog);

        TMP_Text instructions = CreateText(
            "Instructions",
            panelRect,
            17f,
            new Color(0.12f, 0.16f, 0.18f, 1f),
            TextAlignmentOptions.Center);
        RectTransform instructionsRect = instructions.rectTransform;
        instructionsRect.anchorMin = new Vector2(0f, 1f);
        instructionsRect.anchorMax = new Vector2(1f, 1f);
        instructionsRect.pivot = new Vector2(0.5f, 1f);
        instructionsRect.anchoredPosition = new Vector2(0f, -106f);
        instructionsRect.sizeDelta = new Vector2(-50f, 42f);
        instructions.text =
            "Choose one option. Selecting an occupied color swaps the two players.";

        pawnChoiceOptionButtons = new Button[pawnOptions.Length];
        pawnChoiceOptionBackgrounds = new Image[pawnOptions.Length];
        pawnChoiceOptionPreviews = new Image[pawnOptions.Length];
        pawnChoiceOptionNames = new TMP_Text[pawnOptions.Length];
        pawnChoiceOptionStatuses = new TMP_Text[pawnOptions.Length];

        const int columnCount = 2;
        const float cardWidth = 310f;
        const float cardHeight = 116f;
        const float horizontalGap = 20f;
        const float verticalGap = 18f;
        const float gridTop = 168f;

        for (int optionIndex = 0; optionIndex < pawnOptions.Length; optionIndex++)
        {
            int row = optionIndex / columnCount;
            int column = optionIndex % columnCount;
            float x = (column - 0.5f) * (cardWidth + horizontalGap);
            float y = -gridTop - row * (cardHeight + verticalGap);

            RectTransform cardRect = CreateRectTransform(
                $"{pawnOptions[optionIndex].DisplayName} Option",
                panelRect);
            cardRect.anchorMin = new Vector2(0.5f, 1f);
            cardRect.anchorMax = new Vector2(0.5f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.anchoredPosition = new Vector2(x, y);
            cardRect.sizeDelta = new Vector2(cardWidth, cardHeight);

            Image cardImage = cardRect.gameObject.AddComponent<Image>();
            Button cardButton = cardRect.gameObject.AddComponent<Button>();
            cardButton.targetGraphic = cardImage;

            int capturedOptionIndex = optionIndex;
            cardButton.onClick.AddListener(
                () => ChoosePawnOption(capturedOptionIndex));

            RectTransform previewRect = CreateRectTransform("Preview", cardRect);
            previewRect.anchorMin = new Vector2(0f, 0.5f);
            previewRect.anchorMax = new Vector2(0f, 0.5f);
            previewRect.pivot = new Vector2(0f, 0.5f);
            previewRect.anchoredPosition = new Vector2(20f, 0f);
            previewRect.sizeDelta = new Vector2(70f, 70f);
            Image previewImage = previewRect.gameObject.AddComponent<Image>();
            previewImage.raycastTarget = false;

            TMP_Text optionName = CreateText(
                "Name",
                cardRect,
                21f,
                Color.white,
                TextAlignmentOptions.BottomLeft);
            RectTransform optionNameRect = optionName.rectTransform;
            optionNameRect.anchorMin = Vector2.zero;
            optionNameRect.anchorMax = Vector2.one;
            optionNameRect.offsetMin = new Vector2(108f, 49f);
            optionNameRect.offsetMax = new Vector2(-15f, -12f);

            TMP_Text optionStatus = CreateText(
                "Status",
                cardRect,
                13f,
                new Color(0.72f, 0.84f, 0.84f, 1f),
                TextAlignmentOptions.TopLeft);
            RectTransform optionStatusRect = optionStatus.rectTransform;
            optionStatusRect.anchorMin = Vector2.zero;
            optionStatusRect.anchorMax = Vector2.one;
            optionStatusRect.offsetMin = new Vector2(108f, 12f);
            optionStatusRect.offsetMax = new Vector2(-15f, -57f);

            pawnChoiceOptionButtons[optionIndex] = cardButton;
            pawnChoiceOptionBackgrounds[optionIndex] = cardImage;
            pawnChoiceOptionPreviews[optionIndex] = previewImage;
            pawnChoiceOptionNames[optionIndex] = optionName;
            pawnChoiceOptionStatuses[optionIndex] = optionStatus;
        }

        pawnChoiceOverlay.SetActive(false);
    }

    private void RefreshPawnChoiceDialog()
    {
        for (int optionIndex = 0; optionIndex < pawnOptions.Length; optionIndex++)
        {
            PawnSelectionOption option = pawnOptions[optionIndex];
            bool isSelected =
                selectedPawnOptionIndices[editingPlayerIndex] == optionIndex;
            int ownerIndex = FindActivePlayerUsingOption(optionIndex);

            pawnChoiceOptionBackgrounds[optionIndex].color = isSelected
                ? new Color(0.055f, 0.42f, 0.46f, 1f)
                : new Color(0.065f, 0.105f, 0.135f, 1f);

            Image preview = pawnChoiceOptionPreviews[optionIndex];
            preview.sprite = option.PreviewSprite;
            preview.preserveAspect = option.PreviewSprite != null;
            preview.color = option.PreviewSprite == null
                ? option.PreviewColor
                : Color.white;

            pawnChoiceOptionNames[optionIndex].text =
                option.DisplayName.ToUpperInvariant();

            if (isSelected)
            {
                pawnChoiceOptionStatuses[optionIndex].text = "SELECTED";
            }
            else if (ownerIndex >= 0)
            {
                pawnChoiceOptionStatuses[optionIndex].text =
                    $"SWAP WITH PLAYER {ownerIndex + 1}";
            }
            else
            {
                pawnChoiceOptionStatuses[optionIndex].text = "AVAILABLE";
            }

            pawnChoiceOptionButtons[optionIndex].interactable = true;
        }
    }

    private int FindActivePlayerUsingOption(int optionIndex)
    {
        for (int playerIndex = 0; playerIndex < PlayerCount; playerIndex++)
        {
            if (selectedPawnOptionIndices[playerIndex] == optionIndex)
            {
                return playerIndex;
            }
        }

        return -1;
    }

    private RectTransform CreateRectTransform(string objectName, Transform parent)
    {
        var createdObject = new GameObject(objectName, typeof(RectTransform));
        createdObject.layer = gameObject.layer;

        RectTransform rectTransform = createdObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        return rectTransform;
    }

    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment)
    {
        RectTransform rectTransform = CreateRectTransform(objectName, parent);
        TextMeshProUGUI text = rectTransform.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_Text template = playerRowLabels[0];

        text.font = template.font;
        text.fontSharedMaterial = template.fontSharedMaterial;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static void StretchToParent(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private void EnsureUniqueActivePawnSelections(int activePlayerCount)
    {
        var usedOptionIndices = new HashSet<int>();

        for (int playerIndex = 0; playerIndex < activePlayerCount; playerIndex++)
        {
            int optionIndex = selectedPawnOptionIndices[playerIndex];
            if (optionIndex >= 0 && optionIndex < pawnOptions.Length &&
                usedOptionIndices.Add(optionIndex))
            {
                continue;
            }

            for (int candidateIndex = 0;
                 candidateIndex < pawnOptions.Length;
                 candidateIndex++)
            {
                if (!usedOptionIndices.Add(candidateIndex))
                {
                    continue;
                }

                selectedPawnOptionIndices[playerIndex] = candidateIndex;
                break;
            }
        }
    }

    private void RefreshAllPawnRows()
    {
        for (int index = 0; index < playerRows.Length; index++)
        {
            RefreshPawnRow(index);
        }
    }

    private void RefreshPawnRow(int playerIndex)
    {
        PawnSelectionOption option =
            pawnOptions[selectedPawnOptionIndices[playerIndex]];
        Image previewImage = pawnPreviewImages[playerIndex];

        previewImage.sprite = option.PreviewSprite;
        previewImage.preserveAspect = option.PreviewSprite != null;
        previewImage.color = option.PreviewSprite == null
            ? option.PreviewColor
            : Color.white;

        playerRowLabels[playerIndex].text =
            $"<b>PLAYER {playerIndex + 1}</b>" +
            $"                                                                  " +
            $"<b>{option.DisplayName.ToUpperInvariant()} PAWN</b>   CHOOSE >";
    }

    private void ValidateConfiguration()
    {
        if (maximumPlayers < minimumPlayers)
        {
            throw new InvalidOperationException(
                $"{name}'s maximum player count is lower than its minimum.");
        }

        if (playerCountSlider == null || playerCountLabel == null)
        {
            throw new InvalidOperationException(
                $"{name}'s player-count presentation is incomplete.");
        }

        if (playerRows == null || playerNameFields == null ||
            playerRowLabels == null || pawnPreviewImages == null ||
            playerRows.Length != playerNameFields.Length ||
            playerRows.Length != playerRowLabels.Length ||
            playerRows.Length != pawnPreviewImages.Length)
        {
            throw new InvalidOperationException(
                $"{name} must have a name field, label, and pawn preview for every player row.");
        }

        if (maximumPlayers > playerRows.Length)
        {
            throw new InvalidOperationException(
                $"{name} supports {maximumPlayers} players but only has {playerRows.Length} rows.");
        }

        if (pawnOptions == null || pawnOptions.Length < maximumPlayers)
        {
            throw new InvalidOperationException(
                $"{name} needs at least {maximumPlayers} pawn choices.");
        }

        var pawnIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < pawnOptions.Length; index++)
        {
            PawnSelectionOption option = pawnOptions[index];
            if (option == null || string.IsNullOrWhiteSpace(option.PawnId) ||
                string.IsNullOrWhiteSpace(option.DisplayName))
            {
                throw new InvalidOperationException(
                    $"{name} has an incomplete pawn choice at index {index}.");
            }

            if (!pawnIds.Add(option.PawnId))
            {
                throw new InvalidOperationException(
                    $"{name} has duplicate pawn ID '{option.PawnId}'.");
            }
        }

        for (int index = 0; index < playerRows.Length; index++)
        {
            if (playerRows[index] == null || playerNameFields[index] == null ||
                playerRowLabels[index] == null || pawnPreviewImages[index] == null)
            {
                throw new InvalidOperationException(
                    $"{name} has an incomplete player row at index {index}.");
            }
        }
    }
}
