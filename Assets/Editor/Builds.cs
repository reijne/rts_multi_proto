using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
///     Makes a version of the game that starts without Unity, in the folder Builds,
///     and one zip file of it that itch.io takes. Git ignores that folder.
/// </summary>
public static class Builds
{
    const string mainMenu = "Assets/08_Scenes/MainMenu.unity";
    const string folder = "Builds";

    [MenuItem("Build/For the browser")]
    public static void BuildForBrowser()
    {
        // Slower to make, but a lot smaller to download.
        PlayerSettings.SetIl2CppCodeGeneration(
            NamedBuildTarget.WebGL,
            Il2CppCodeGeneration.OptimizeSize
        );

        const string page = folder + "/Browser";
        if (build(BuildTarget.WebGL, page, page))
            pack(page, page + ".zip");
    }

    [MenuItem("Build/For Windows")]
    public static void BuildForWindows()
    {
        const string game = folder + "/Windows";
        string name = PlayerSettings.productName;
        if (build(BuildTarget.StandaloneWindows64, game, $"{game}/{name}.exe"))
            pack(game, $"{folder}/{name} (Windows).zip");
    }

    static void pack(string directory, string zip)
    {
        // Unity's own notes for finding errors, not for the players.
        foreach (
            string notes in Directory.GetDirectories(directory, "*DoNotShip")
        )
            Directory.Delete(notes, true);

        File.Delete(zip);
        ZipFile.CreateFromDirectory(directory, zip);
        Debug.Log($"Packed {zip}: {new FileInfo(zip).Length / 1024 / 1024} MB");
        reveal(zip);
    }

    /// <returns> Whether it worked. </returns>
    static bool build(BuildTarget target, string directory, string path)
    {
        // So no files of an older version end up in the zip.
        if (Directory.Exists(directory))
            Directory.Delete(directory, true);

        BuildReport report = BuildPipeline.BuildPlayer(
            getScenes(),
            path,
            target,
            BuildOptions.None
        );
        BuildSummary summary = report.summary;

        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError(
                $"No build for {target}: {summary.totalErrors} errors"
            );
            return false;
        }

        Debug.Log(
            $"Built {path}: {getSize(directory) / 1024 / 1024} MB "
                + $"in {summary.totalTime.TotalMinutes:F1} minutes"
        );
        return true;
    }

    static void reveal(string path)
    {
        if (!Application.isBatchMode)
            EditorUtility.RevealInFinder(Path.GetFullPath(path));
    }

    static long getSize(string directory) =>
        new DirectoryInfo(directory)
            .GetFiles("*", SearchOption.AllDirectories)
            .Sum(file => file.Length);

    /// <summary> The main menu and every map that the player can choose. </summary>
    static string[] getScenes()
    {
        MapList maps = AssetDatabase
            .FindAssets($"t:{nameof(MapList)}")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<MapList>)
            .First();

        return maps.Maps
            .Append(maps.Practice)
            .Select(
                map =>
                    EditorBuildSettings.scenes
                        .First(
                            scene =>
                                Path.GetFileNameWithoutExtension(scene.path)
                                == map.scene
                        )
                        .path
            )
            .Prepend(mainMenu)
            .ToArray();
    }
}
