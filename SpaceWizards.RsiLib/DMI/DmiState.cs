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
    bool Rewind = false,
    bool Movement = false)
{
    public static int GetRewindIndex(int currentIndex, int totalFrames)
    {
        return totalFrames - currentIndex - 1;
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
                for (var i = count - 2; i >= 0; i--)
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
