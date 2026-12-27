using UnityEngine;

/// <summary>
///     Tells the player what happens in the match: the portal and the end.
/// </summary>
public class MatchSounds : MonoBehaviour
{
    void Start()
    {
        if (Match.singleton != null)
            Match.singleton.OnEnded += playEnd;

        foreach (
            CapturePoint point in FindObjectsByType<CapturePoint>(
                FindObjectsSortMode.None
            )
        )
            point.OnCaptured += () => playCapture(point);
    }

    static void playEnd() =>
        SoundPlayer.Play(Match.singleton.IsWon ? Sound.Victory : Sound.Defeat);

    static void playCapture(CapturePoint point) =>
        SoundPlayer.Play(
            point.Owner == EntityActor.player
                ? Sound.PortalCaptured
                : Sound.PortalLost
        );
}
