using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PropertiesWindowView : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private GameObject cityGroupPrefab; 
    [SerializeField] private GameObject propertyRowPrefab; 

    [Header("References")]
    [SerializeField] private GameObject propertyPanel; 
    [SerializeField] private Transform content; 
    [SerializeField] private TextMeshProUGUI propertyCountText; 

    private void Awake() 
    {
        ClosePropertiesWindow();
    }

    public void TogglePropertiesWindowView()
    {
        if (propertyPanel.activeSelf)
        {
            ClosePropertiesWindow();
        }
        else
        {
            OpenPropertiesWindow();
        }
    }

    private void OpenPropertiesWindow()
    {
        propertyPanel.SetActive(true);
    }

    public void ClosePropertiesWindow()
    {
        propertyPanel.SetActive(false);
    }

    public void Refresh(PlayerState player,
                        BoardDefinitionSO boardDefinition, IMortgageStateReader mortgages = null)
    {
        propertyCountText.text = $"Properties · {player.OwnedProperties.Count}                        +";

        ClearGroups();

        var cityGroups = new Dictionary<PropertyGroup, Transform>();
        var ownedCounts = new Dictionary<PropertyGroup, int>();

        foreach (PropertyDefinitionSO property in player.OwnedProperties)
        {
            ownedCounts.TryGetValue(property.Group, out int count);
            ownedCounts[property.Group] = count + 1;
        }

        foreach (PropertyDefinitionSO property in player.OwnedProperties)
        {
            // Have we already created this property's city group?
            if (!cityGroups.TryGetValue(property.Group, out Transform cityGroup))
            {
                GameObject groupObject = Instantiate(cityGroupPrefab, content);
                cityGroup = groupObject.transform;

                cityGroups.Add(property.Group, cityGroup);

                TextMeshProUGUI header = cityGroup.Find("CityHeader").GetComponent<TextMeshProUGUI>();
                string cityName = string.IsNullOrWhiteSpace(property.CityName)
                    ? property.Group.ToString()
                    : property.CityName;
                string color = ColorUtility.ToHtmlStringRGB(property.PropertyColor);
                int total = boardDefinition.CountPropertiesInGroup(property.Group);

                header.text = $"<color=#{color}>\u25A0</color>  {cityName} \u00B7 {ownedCounts[property.Group]}/{total}";
            }

            GameObject rowObject = Instantiate(propertyRowPrefab, cityGroup);

            TextMeshProUGUI rowText = rowObject.GetComponent<TextMeshProUGUI>();
            rowText.text = $"    {property.DisplayName}" +
                (mortgages?.IsMortgaged(property) == true ? " <color=#A51D28>[MORTGAGED]</color>" : string.Empty);
        }
    }

    private void ClearGroups()
    {
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            GameObject group = content.GetChild(i).gameObject;

            group.SetActive(false);
            group.transform.SetParent(null);
            Destroy(group);
        }
    }
}
