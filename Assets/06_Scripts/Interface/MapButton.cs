using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     One of the maps to choose from, with a picture.
/// </summary>
public class MapButton : MonoBehaviour
{
    [SerializeField]
    Button button;

    [SerializeField]
    Image picture;

    [SerializeField]
    TextMeshProUGUI number;

    [SerializeField]
    TextMeshProUGUI title;

    [SerializeField]
    TextMeshProUGUI description;

    /// <param name="index"> The place in the list, where the first one is 0. </param>
    public void Show(MapList.Map map, int index, Action onClick)
    {
        picture.sprite = map.picture;
        number.text = (index + 1).ToString();
        title.text = map.displayName;
        description.text = map.description;
        button.onClick.AddListener(() => onClick());
    }
}
