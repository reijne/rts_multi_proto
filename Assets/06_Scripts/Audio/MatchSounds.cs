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

        MagicGate gate = FindFirstObjectByType<MagicGate>();
        foreach (
            CapturePoint point in FindObjectsByType<CapturePoint>(
                FindObjectsSortMode.None
            )
        )
            point.OnCaptured += () => playCapture(point, gate);
    }

    void playEnd()
    {
        SoundPlayer.StopTelling();
        if (!Match.singleton.IsWon)
            SoundPlayer.Play(Sound.Defeat);
        else
            SoundPlayer.Play(maps.GetCurrent()?.victorySound ?? Sound.Victory);
    }

    static void playCapture(CapturePoint point, MagicGate gate)
    {
        if (point.Owner != EntityActor.player)
            SoundPlayer.PlayNews(Sound.PortalLost, Sound.TellPortalLost);
        else
            SoundPlayer.PlayNews(Sound.PortalCaptured, getCaptureVoice(gate));
    }

    static Sound getCaptureVoice(MagicGate gate)
    {
        if (!gate)
            return Sound.TellPortalCaptured;
        return gate.Held == gate.Total
            ? Sound.TellGateOpen
            : Sound.TellFirstPortal;
    }
}
