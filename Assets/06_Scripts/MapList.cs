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
    }

    [SerializeField]
    Map[] maps = { };
    public Map[] Maps => maps;

    /// <summary> The scene we start with, and go back to. </summary>
    const string mainMenu = "MainMenu";

    /// <summary> Which map we play now, or -1 in any other scene. </summary>
    int current =>
        Array.FindIndex(
            maps,
            map => map.scene == SceneManager.GetActiveScene().name
        );

    public bool IsLast => maps.Length > 0 && current == maps.Length - 1;

    /// <returns> Nothing when this scene is not one of the maps. </returns>
    public Map GetNext() =>
        current < 0 ? null : maps[(current + 1) % maps.Length];

    public static void Load(Map map) => load(map.scene);

    public static void LoadAgain() => load(SceneManager.GetActiveScene().name);

    public static void LoadMainMenu() => load(mainMenu);

    static void load(string scene)
    {
        // The next scene runs at the normal speed, however we leave this one.
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
