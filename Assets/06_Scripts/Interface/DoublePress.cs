using UnityEngine;

/// <summary>
///     Tells whether a key or button is used twice, shortly after each other.
/// </summary>
public class DoublePress
{
    const float longestPause = 0.4f;

    float lastPress = float.NegativeInfinity;

    /// <returns> Whether this is the second press. </returns>
    public bool Press()
    {
        bool isSecond = Time.unscaledTime - lastPress < longestPause;
        lastPress = isSecond ? float.NegativeInfinity : Time.unscaledTime;
        return isSecond;
    }
}
