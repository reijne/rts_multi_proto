using System;
using TMPro;
using UnityEngine;

public class ResourceController : MonoBehaviour
{
    public static ResourceController singleton { get; private set; }

    public TextMeshProUGUI resourceText;

    [Tooltip("How much gold the player has at the start of this map.")]
    [SerializeField]
    private int startingGold = 100;

    public int Gold { get; private set; }

    /// <summary> All the gold we got during this match. </summary>
    public int GoldEarned { get; private set; } = 0;

    /// <summary> All the gold we paid during this match. </summary>
    public int GoldSpent { get; private set; } = 0;

    /// <summary> The player wants something that is too expensive. </summary>
    public event Action OnRefused;

    void Awake()
    {
        if (singleton != null && singleton != this)
        {
            Destroy(gameObject);
            return;
        }

        singleton = this;
        Gold = startingGold;
        UpdateResourceText();
    }

    public void AddGold(int amount)
    {
        Gold += amount;
        GoldEarned += amount;
        UpdateResourceText();
    }

    /// <summary> Return what we paid, so this does not count as earned. </summary>
    public void GiveBack(int amount)
    {
        Gold += amount;
        GoldSpent -= amount;
        UpdateResourceText();
    }

    public bool TrySpendGold(int amount)
    {
        if (Gold >= amount)
        {
            Gold -= amount;
            GoldSpent += amount;
            UpdateResourceText();
            return true;
        }
        return false;
    }

    /// <summary> Tell the player that there is not enough gold for this. </summary>
    public void Refuse()
    {
        SoundPlayer.Play(Sound.NotEnoughGold);
        OnRefused?.Invoke();
    }

    void UpdateResourceText()
    {
        resourceText.text = $"{Gold} <size=70%>gold</size>";
    }
}
