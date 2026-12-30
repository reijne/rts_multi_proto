/// <summary>
///     What the player has to do to win.
/// </summary>
public interface IGoal
{
    /// <summary> In a few words, with how far the player is. </summary>
    string Text { get; }

    bool IsReached { get; }

    /// <summary> What the player did, for after the match. </summary>
    string WonText { get; }
}
