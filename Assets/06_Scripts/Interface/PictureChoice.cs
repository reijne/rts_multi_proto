using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     A setting with a few pictures next to each other, and the player clicks on
///     the best one.
/// </summary>
public class PictureChoice : MonoBehaviour
{
    [SerializeField]
    Button[] pictures;

    [Tooltip("Around the chosen picture, one for each of them.")]
    [SerializeField]
    GameObject[] marks;

    /// <summary> The player clicked on one, counted from 0. </summary>
    public event Action<int> OnChanged;

    void Awake()
    {
        for (int i = 0; i < pictures.Length; i++)
        {
            int place = i;
            pictures[i].OnPress(() =>
            {
                Show(place);
                OnChanged?.Invoke(place);
            });
        }
    }

    public void Show(int chosen)
    {
        for (int i = 0; i < marks.Length; i++)
            marks[i].SetActive(i == chosen);
    }
}
