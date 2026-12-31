using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
///     All maps, in the order to play them.
/// </summary>
[CreateAssetMenu(fileName = "MapList", menuName = "Scriptable Objects/MapList")]
public class MapList : ScriptableObject
{
    [Serializable]
    public class Map
    {
        [Tooltip("The name of the scene, which also has to be in the build.")]
        public string scene;

        public string displayName;

        [Tooltip("What to expect, in one or two short sentences.")]
        [TextArea]
        public string description;

        public Sprite picture;

        [Tooltip(
            "Until the player has won here. It should not give the map away."
        )]
        public Sprite pictureBefore;

        [Tooltip("What happened here before, told when the match starts.")]
        [TextArea]
        public string story;

        public Sound storyVoice = Sound.None;

        [Tooltip("What we hear when the player wins here.")]
        public Sound victorySound = Sound.Victory;
    }

    [SerializeField]
    Map[] maps = { };
    public Map[] Maps => maps;

    [Tooltip(
        "To learn how to play. It is not one of the maps, so nothing waits for it."
    )]
    [SerializeField]
    Map practice;
    public Map Practice => practice;

    /// <summary> The scene we start with, and go back to. </summary>
    const string mainMenu = "MainMenu";
    const string gameName = "For the Crown";

    // Time to read a tip. The player saw one already when trying again.
    const float secondsToRead = 2.5f;
    const float secondsToReadAgain = 1f;

    // The map we play now, as the player knows it.
    static string currentName = gameName;

    static bool isPlaying(Map map) =>
        map.scene == SceneManager.GetActiveScene().name;

    /// <summary> Which map we play now, or -1 in any other scene. </summary>
    int current => Array.FindIndex(maps, isPlaying);

    /// <returns> Nothing when this scene is not one of the maps. </returns>
    public Map GetCurrent() =>
        isPlaying(practice)
            ? practice
            : current < 0
                ? null
                : maps[current];

    /// <returns> Nothing when this is the last map, or not a map at all. </returns>
    public Map GetNext()
    {
        if (isPlaying(practice))
            return maps[0];

        return current < 0 || current + 1 == maps.Length
            ? null
            : maps[current + 1];
    }

    const string wonSetting = "Map.Won.";

    /// <summary> Whether the player ever won this map, on this computer. </summary>
    public static bool IsWon(Map map) =>
        PlayerPrefs.GetInt(wonSetting + map.scene, 0) == 1;

    static void setWon(Map map, bool isWon)
    {
        PlayerPrefs.SetInt(wonSetting + map.scene, isWon ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary> The player won the map we play now. </summary>
    public void WinCurrent()
    {
        if (current >= 0)
            setWon(maps[current], true);
    }

    /// <summary>
    ///     The map to win first, before this one opens.
    /// </summary>
    /// <returns> Nothing when the player can play this map. </returns>
    public Map GetLock(Map map)
    {
        int index = Array.IndexOf(maps, map);
        bool isOpen = index == 0 || IsWon(map) || IsWon(maps[index - 1]);
        return isOpen ? null : maps[index - 1];
    }

    /// <summary> Whether the player chose this map, so not when trying again. </summary>
    public static bool IsFirstTry { get; private set; } = false;

    public static void Load(Map map)
    {
        IsFirstTry = true;
        currentName = map.displayName;
        LoadingScreen.Load(map.scene, currentName, secondsToRead);
    }

    public static void LoadAgain()
    {
        IsFirstTry = false;
        LoadingScreen.Load(
            SceneManager.GetActiveScene().name,
            currentName,
            secondsToReadAgain
        );
    }

    public static void LoadMainMenu() =>
        LoadingScreen.Load(mainMenu, gameName, secondsToReadAgain);

#if UNITY_EDITOR
    [UnityEditor.MenuItem("RTS/Open all maps")]
    static void openAll() => setAll(true);

    [UnityEditor.MenuItem("RTS/Start again with the first map")]
    static void closeAll() => setAll(false);

    static void setAll(bool isWon)
    {
        foreach (string id in UnityEditor.AssetDatabase.FindAssets("t:MapList"))
            foreach (
                Map map in UnityEditor.AssetDatabase
                    .LoadAssetAtPath<MapList>(
                        UnityEditor.AssetDatabase.GUIDToAssetPath(id)
                    )
                    .maps
            )
                setWon(map, isWon);
    }
#endif
}
