using System.Collections.Generic;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SpaceWizards.RsiLib.Directions;
using SpaceWizards.RsiLib.RSI;

namespace SpaceWizards.RsiLib.DMI;

public record DmiState(
    string Name,
    DirectionType Directions = DirectionType.None,
    int Frames = 1,
    List<float>? Delay = null,
    bool Rewind = false)
{
    /// <summary>
    /// How many frames it takes to play this state once.
    /// BYOND plays a rewinding state with 3 frames as 1, 2, 3, 2 and then starts over: neither end is shown twice.
    /// </summary>
    public static int GetPlayedFrames(int frames, bool rewind)
    {
        return rewind && frames > 1 ? frames * 2 - 2 : frames;
    }

    /// <summary>
    /// The original frame shown at an index on the way back of a rewinding state.
    /// </summary>
    /// <param name="currentIndex">Index in the played frames.</param>
    /// <param name="totalFrames">Total from <see cref="GetPlayedFrames"/>.</param>
    public static int GetRewindIndex(int currentIndex, int totalFrames)
    {
        return totalFrames - currentIndex;
    }

    public RsiState ToRsiState(Image<Rgba32>[,] frames)
    {
        var delays = new List<List<float>>();
        var delay = Delay;

        if (delay != null)
        {
            var count = delay.Count;
            if (Rewind && count > 1)
            {
                for (var i = count - 2; i > 0; i--)
                {
                    delay.Add(delay[i]);
                }
            }

            for (var i = 0; i < (int) Directions; i++)
            {
                delays.Add(delay);
            }
        }

        return new RsiState(Name, Directions, delays, frames: frames);
    }
}
