using System;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace SpaceWizards.RsiLib.RSI;

internal static class ImageCopyExtensions
{
    /// <summary>
    ///     Copies the pixels of a frame into a larger image as they are leaving out any outside of the frame size.
    /// </summary>
    public static void CopyTo(this Image<Rgba32> frame, Image<Rgba32> target, int targetX, int targetY, RsiSize size)
    {
        for (var y = 0; y < Math.Min(frame.Height, size.Y); y++)
        {
            for (var x = 0; x < Math.Min(frame.Width, size.X); x++)
            {
                target[targetX + x, targetY + y] = frame[x, y];
            }
        }
    }
}
