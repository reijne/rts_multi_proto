using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     One of the maps to choose from, with a picture. It stays locked until the
///     player has won the map before it.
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

    [Tooltip("Covers the picture while the map is locked.")]
    [SerializeField]
    GameObject locked;

    [Tooltip("Shown when the player has won this map.")]
    [SerializeField]
    GameObject won;

    /// <param name="index"> The place in the list, where the first one is 0. </param>
    public void Show(MapList maps, int index, Action onClick)
    {
        MapList.Map map = maps.Maps[index];
        MapList.Map first = maps.GetLock(map);
        bool isWon = MapList.IsWon(map);

        picture.sprite = isWon ? map.picture : map.pictureBefore;
        number.text = (index + 1).ToString();
        title.text = map.displayName;
        description.text =
            first == null
                ? map.description
                : $"Win {first.displayName} to open this map.";

        won.SetActive(isWon);
        locked.SetActive(first != null);
        button.interactable = first == null;
        button.onClick.AddListener(() => onClick());
    }
}
