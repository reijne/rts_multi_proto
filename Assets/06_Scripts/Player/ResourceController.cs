using TMPro;
using UnityEngine;

public class ResourceController : MonoBehaviour
{
    public static ResourceController singleton { get; private set; }

    public TextMeshProUGUI resourceText;
    public TextMeshProUGUI globalQueueText;

    [Tooltip("How much gold the player has at the start of this map.")]
    [SerializeField]
    private int startingGold = 100;

    public int Gold { get; private set; }

    /// <summary> All the gold we got during this match. </summary>
    public int GoldEarned { get; private set; } = 0;
    public int GlobalQueue { get; private set; } = 0;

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

    public bool TrySpendGold(int amount)
    {
        if (Gold >= amount)
        {
            Gold -= amount;
            UpdateResourceText();
            return true;
        }
        return false;
    }

    void UpdateResourceText()
    {
        resourceText.text = $"{Gold} <size=70%>gold</size>";
    }

    public void IncrementGlobalQueue(int amount)
    {
        GlobalQueue += amount;
        UpdateGlobalQueueText();
    }

    public void DecrementGlobalQueue()
    {
        GlobalQueue -= 1;
        UpdateGlobalQueueText();
    }

    void UpdateGlobalQueueText()
    {
        globalQueueText.text = GlobalQueue.ToString();
    }
}
