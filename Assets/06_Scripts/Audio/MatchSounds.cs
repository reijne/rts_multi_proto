using UnityEngine;

/// <summary>
///     Tells the player what happens in the match: the start, the portal and the
///     end.
/// </summary>
public class MatchSounds : MonoBehaviour
{
    void Start()
    {
        SoundPlayer.Play(Sound.MatchStart);

        if (Match.singleton != null)
            Match.singleton.OnEnded += playEnd;

        foreach (
            CapturePoint point in FindObjectsByType<CapturePoint>(
                FindObjectsSortMode.None
            )
        )
            point.OnCaptured += () => playCapture(point);
    }

    static void playEnd()
    {
        SoundPlayer.StopTelling();
        if (!Match.singleton.IsWon)
            SoundPlayer.Play(Sound.Defeat);
        else
            SoundPlayer.Play(isLastMap() ? Sound.VictoryLast : Sound.Victory);
    }

    static bool isLastMap()
    {
        var screen = FindFirstObjectByType<MatchEndScreen>();
        return screen != null && screen.IsLastMap;
    }

    static void playCapture(CapturePoint point)
    {
        if (point.Owner == EntityActor.player)
            SoundPlayer.PlayNews(
                Sound.PortalCaptured,
                Sound.TellPortalCaptured
            );
        else
            SoundPlayer.PlayNews(Sound.PortalLost, Sound.TellPortalLost);
    }
}
