using System;
using GameFeedback;
using TMPro;
using UnityEngine;

// An amount of money that counts to its new value and shows the change in green or red.
[DisallowMultipleComponent]
public sealed class MoneyLabel : MonoBehaviour
{
    [SerializeField] private CountFeelSO settings;
    [SerializeField] private TMP_Text amount;
    [SerializeField] private TMP_Text change;
    [SerializeField] private CanvasGroup changeGroup;
    [Tooltip("Can be empty.")]
    [SerializeField] private UiParticles gainEffect;
    [Tooltip("Can be empty.")]
    [SerializeField] private UiParticles lossEffect;

    private AmountCounter counter;
    private AmountCounter Counter => counter ??= new AmountCounter(settings.Feel);

    private void Awake()
    {
        if (settings == null || amount == null || change == null || changeGroup == null)
            throw new InvalidOperationException($"{name}'s money references are incomplete.");
    }

    private void Update()
    {
        if (!Counter.IsMoving) return;

        Counter.Advance(Time.unscaledDeltaTime);
        Refresh();
    }

    public void Show(int money)
    {
        Counter.Set(money);
        Refresh();
    }

    public void CountTo(int money)
    {
        if (!isActiveAndEnabled)
        {
            Show(money);
            return;
        }

        int difference = money - Counter.Target;
        Counter.CountTo(money);
        Refresh();
        ShowEffect(difference);
    }

    private void ShowEffect(int difference)
    {
        UiParticles effect = difference > 0 ? gainEffect : lossEffect;
        if (difference != 0 && effect != null) effect.Play();
    }

    private void Refresh()
    {
        amount.text = MoneyText.Format(Counter.Shown);
        changeGroup.alpha = Counter.ChangeVisibility;
        if (Counter.Change == 0) return;

        change.text = MoneyText.FormatChange(Counter.Change);
        change.color = settings.Feel.ColorOf(Counter.Change);
    }
}
