using UnityEngine;

/// <summary>
///     Tells the player what happens in the match: the start, the portal and the
///     end.
/// </summary>
public class MatchSounds : MonoBehaviour
{
    [SerializeField]
    MapList maps;

    // First the building, then the news.
    const float secondsToCollapse = 1f;

    MagicGate gate;
    bool isGateOpen = false;

    void Start()
    {
        SoundPlayer.Play(Sound.MatchStart);

        if (Match.singleton != null)
        {
            Match.singleton.OnEnded += playEnd;
            Match.singleton.OnRaided += tellRaided;
        }

        gate = FindFirstObjectByType<MagicGate>();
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

    static void tellRaided() =>
        SoundPlayer.Tell(
            Match.singleton.Raid.Left == 1
                ? Sound.TellOneLeft
                : Sound.TellRaided,
            secondsToCollapse
        );

    void playCapture(CapturePoint point)
    {
        if (point.Owner != EntityActor.player)
            SoundPlayer.PlayNews(Sound.PortalLost, Sound.TellPortalLost, true);
        else
            SoundPlayer.PlayNews(Sound.PortalCaptured, getCaptureVoice(), true);
    }

    Sound getCaptureVoice()
    {
        if (gate == null || isGateOpen)
            return Sound.TellPortalCaptured;

        isGateOpen = gate.Held == gate.Total;
        return isGateOpen ? Sound.TellGateOpen : Sound.TellFirstPortal;
    }
}
