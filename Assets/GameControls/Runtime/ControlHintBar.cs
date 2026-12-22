using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GameControls
{
    // Explains the two buttons that work in every window, whenever they do something.
    [DisallowMultipleComponent]
    public sealed class ControlHintBar : MonoBehaviour
    {
        [SerializeField] private EventSystem events;
        [SerializeField] private ControlStateSO state;
        [SerializeField] private GameObject content;
        [SerializeField] private GameObject select;
        [SerializeField] private GameObject back;

        private void Awake()
        {
            if (events == null || state == null || content == null || select == null || back == null)
                throw new InvalidOperationException($"{name}'s hint bar is incomplete.");
        }

        private void LateUpdate()
        {
            bool isUsed = state.Controller != null && state.TopArea != null;
            bool canSelect = isUsed && events.currentSelectedGameObject != null;
            bool canGoBack = isUsed && state.TopArea.OffersBack;

            select.SetActive(canSelect);
            back.SetActive(canGoBack);
            content.SetActive(canSelect || canGoBack);
        }
    }
}
