using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
///     A scroll with a tip, while another map or the main menu opens. It stays
///     there until the new scene is ready.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    [SerializeField]
    CanvasGroup content;

    [SerializeField]
    TextMeshProUGUI title;

    [SerializeField]
    TextMeshProUGUI tip;

    [SerializeField]
    TurningCrown crown;

    [Tooltip("One of these at a time, one after the other.")]
    [TextArea]
    [SerializeField]
    string[] tips = { };

    // In a folder called Resources, because every scene can start this.
    const string prefab = "LoadingScreen";
    const float secondsToFade = 0.25f;

    // How far a scene comes, before it needs our permission to start.
    const float ready = 0.9f;

    static LoadingScreen current = null;
    static int nextTip = -1;

    /// <summary> Go to another scene. </summary>
    /// <param name="title"> Where we are going. </param>
    /// <param name="seconds"> Time to read the tip, a click skips it. </param>
    public static void Load(string scene, string title, float seconds)
    {
        // Already on our way.
        if (current != null)
            return;

        current = Instantiate(Resources.Load<LoadingScreen>(prefab));
        DontDestroyOnLoad(current.gameObject);
        current.title.text = title;
        current.tip.text = current.pickTip();
        current.StartCoroutine(current.load(scene, seconds));
    }

    string pickTip()
    {
        if (nextTip < 0)
            nextTip = Random.Range(0, tips.Length);

        string next = tips[nextTip++ % tips.Length];
        // In a browser another key makes a group, see ControlGroups.
        return Game.IsInBrowser ? next.Replace("Ctrl", "Alt") : next;
    }

    IEnumerator load(string scene, float seconds)
    {
        yield return fade(0f, 1f);

        Application.backgroundLoadingPriority = ThreadPriority.High;
        AsyncOperation loading = SceneManager.LoadSceneAsync(scene);
        loading.allowSceneActivation = false;
        for (
            float passed = 0f;
            loading.progress < ready || passed < seconds;
            passed += Time.unscaledDeltaTime
        )
        {
            if (Input.anyKeyDown)
                passed = seconds;
            yield return null;
        }

        // The next scene runs at the normal speed, however we leave this one.
        Time.timeScale = 1f;
        loading.allowSceneActivation = true;
        while (!loading.isDone)
            yield return null;

        current = null;
        content.blocksRaycasts = false;
        crown.Hide();
        yield return fade(1f, 0f);
        Destroy(gameObject);
    }

    IEnumerator fade(float from, float to)
    {
        for (float passed = 0f; passed < secondsToFade; )
        {
            // The first moments of a scene can take long.
            passed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            content.alpha = Mathf.Lerp(from, to, passed / secondsToFade);
            yield return null;
        }
    }
}
