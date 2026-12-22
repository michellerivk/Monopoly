using GameControls;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MainMenuCardNavigation : MonoBehaviour
{
    private static readonly int Online = Animator.StringToHash("Online");
    private static readonly int ShowOnlineState = Animator.StringToHash("ShowOnline");
    private static readonly int ShowMenuState = Animator.StringToHash("ShowMenu");

    [SerializeField] private Animator menuAnimator;
    [SerializeField] private Animator onlineAnimator;
    [SerializeField] private CanvasGroup menuCard;
    [SerializeField] private CanvasGroup onlineCard;
    [SerializeField] private ControlArea menuControls;
    [SerializeField] private ControlArea onlineControls;

    private bool showingOnline;
    private bool sliding;
    private bool modalOpen;

    public bool CanOpenRoom => showingOnline && !sliding && !modalOpen;

    private void Awake() => ApplyCardState();

    public void ShowOnline() => SlideTo(true);

    public void ShowMenu() => SlideTo(false);

    public void SetModalOpen(bool open)
    {
        modalOpen = open;
        ApplyCardState();
    }

    private void SlideTo(bool online)
    {
        if (sliding || modalOpen || showingOnline == online) return;

        showingOnline = online;
        sliding = true;
        ApplyCardState();
        menuAnimator.SetBool(Online, online);
        onlineAnimator.SetBool(Online, online);
    }

    private void LateUpdate()
    {
        if (!sliding) return;

        int state = showingOnline ? ShowOnlineState : ShowMenuState;
        if (!HasFinished(menuAnimator, state) || !HasFinished(onlineAnimator, state)) return;

        sliding = false;
        ApplyCardState();
    }

    // A card that slides cannot be clicked, but its buttons keep their colours.
    private void ApplyCardState()
    {
        SetCardState(menuCard, sliding || !showingOnline);
        SetCardState(onlineCard, sliding || showingOnline);
        menuControls.enabled = !sliding && !modalOpen && !showingOnline;
        onlineControls.enabled = !sliding && !modalOpen && showingOnline;
    }

    private static bool HasFinished(Animator animator, int state)
    {
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        return info.shortNameHash == state && info.normalizedTime >= 1f;
    }

    private void SetCardState(CanvasGroup card, bool visible)
    {
        card.alpha = visible ? 1f : 0f;
        card.interactable = visible && !modalOpen;
        card.blocksRaycasts = visible && !modalOpen && !sliding;
    }
}
