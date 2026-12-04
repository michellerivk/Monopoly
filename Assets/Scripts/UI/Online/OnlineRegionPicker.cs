using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class OnlineRegionPicker : MonoBehaviour
{
    [SerializeField] private Button openButton;
    [SerializeField] private GameObject options;
    [SerializeField] private TMP_Text selectionLabel;

    public PhotonRegion SelectedRegion { get; private set; }

    internal void ResetSelection() => SelectRegion((int)PhotonRegion.Automatic);

    internal void SetInteractable(bool interactable)
    {
        openButton.interactable = interactable;
        if (!interactable) CloseOptions();
    }

    public void ToggleOptions() => options.SetActive(!options.activeSelf);

    public void CloseOptions() => options.SetActive(false);

    public void SelectRegion(int region)
    {
        SelectedRegion = (PhotonRegion)region;
        selectionLabel.text = PhotonRegionCatalog.DisplayName(SelectedRegion);
        CloseOptions();
    }
}
