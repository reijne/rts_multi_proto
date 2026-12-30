using UnityEngine;

/// <summary>
///     Tells the player what happens in the match: the start, the portal and the
///     end.
/// </summary>
public class MatchSounds : MonoBehaviour
{
    [SerializeField]
    MapList maps;

    MagicGate gate;
    bool isGateOpen = false;

    void Start()
    {
        SoundPlayer.Play(Sound.MatchStart);

        if (Match.singleton != null)
            Match.singleton.OnEnded += playEnd;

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
