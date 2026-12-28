using System.Collections.Generic;
using NUnit.Framework;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SpaceWizards.RsiLib.Directions;
using SpaceWizards.RsiLib.RSI;

namespace SpaceWizards.RsiLib.Tests.RSI;

[TestFixture]
[TestOf(typeof(RsiState))]
public sealed class RsiUnevenDirectionsTest
{
    [Test]
    [TestCase(3, 1, 2, 1)]
    [TestCase(1, 3, 1, 2)]
    [TestCase(0, 2, 0, 2)]
    [TestCase(2, 2, 2, 2)]
    public void LoadImageTest(params int[] frameCounts)
    {
        var size = new RsiSize(1, 1);
        var delays = new List<List<float>>();
        var total = 0;
        foreach (var count in frameCounts)
        {
            var directionDelays = new List<float>();
            for (var i = 0; i < count; i++)
            {
                directionDelays.Add(0.5f);
            }

            delays.Add(directionDelays);
            total += System.Math.Max(count, 1);
        }

        // Red is the index of the frame in the image, of which some is left empty at the end
        var (rows, columns) = RsiState.GetRowsAndColumns(total);
        using var image = new Image<Rgba32>(columns, rows);
        for (var i = 0; i < total; i++)
        {
            image[i % columns, i / columns] = new Rgba32((byte) (i + 1), 0, 0);
        }

        using var state = new RsiState("state", DirectionType.Cardinal, delays, frames: null);
        state.LoadImage(image, size);

        var index = 0;
        for (var direction = 0; direction < 4; direction++)
        {
            for (var frame = 0; frame < state.DelayLength; frame++)
            {
                if (frame < System.Math.Max(frameCounts[direction], 1))
                    Assert.That(state.Frames[direction, frame]![0, 0].R, Is.EqualTo(++index));
                else
                    Assert.That(state.Frames[direction, frame], Is.Null);
            }
        }

        using var full = state.GetFullImage(size);
        for (var i = 0; i < total; i++)
        {
            Assert.That(full[i % columns, i / columns].R, Is.EqualTo(i + 1));
        }
    }
}
