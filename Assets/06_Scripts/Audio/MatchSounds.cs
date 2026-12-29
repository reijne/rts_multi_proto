using UnityEngine;

/// <summary>
///     Tells the player what happens in the match: the start, the portal and the
///     end.
/// </summary>
public class MatchSounds : MonoBehaviour
{
    [SerializeField]
    MapList maps;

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

    void playEnd()
    {
        SoundPlayer.StopTelling();
        if (!Match.singleton.IsWon)
            SoundPlayer.Play(Sound.Defeat);
        else
            SoundPlayer.Play(maps.GetCurrent()?.victorySound ?? Sound.Victory);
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
