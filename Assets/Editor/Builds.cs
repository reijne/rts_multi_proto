using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
///     Makes a version of the game that starts without Unity, in the folder Builds.
///     Git ignores that folder.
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
        if (!build(BuildTarget.WebGL, page))
            return;

        // The one file that itch.io asks for.
        const string zip = page + ".zip";
        File.Delete(zip);
        ZipFile.CreateFromDirectory(page, zip);
        reveal(zip);
    }

    [MenuItem("Build/For Windows")]
    public static void BuildForWindows()
    {
        string game = $"{folder}/Windows/{PlayerSettings.productName}.exe";
        if (build(BuildTarget.StandaloneWindows64, game))
            reveal(game);
    }

    /// <returns> Whether it worked. </returns>
    static bool build(BuildTarget target, string path)
    {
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
            $"Built {path}: {getSize(path) / 1024 / 1024} MB "
                + $"in {summary.totalTime.TotalMinutes:F1} minutes"
        );
        return true;
    }

    static void reveal(string path)
    {
        if (!Application.isBatchMode)
            EditorUtility.RevealInFinder(Path.GetFullPath(path));
    }

    static long getSize(string path)
    {
        string directory = Directory.Exists(path)
            ? path
            : Path.GetDirectoryName(path);
        return new DirectoryInfo(directory)
            .GetFiles("*", SearchOption.AllDirectories)
            .Sum(file => file.Length);
    }

    /// <summary> The main menu and every map that the player can choose. </summary>
    static string[] getScenes()
    {
        MapList maps = AssetDatabase
            .FindAssets($"t:{nameof(MapList)}")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<MapList>)
            .First();

        return maps.Maps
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
