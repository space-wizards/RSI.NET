using System.Collections.Generic;
using System.Linq;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SpaceWizards.RsiLib.Directions;
using SpaceWizards.RsiLib.DMI;
using NUnit.Framework;
using DmiMetadata = SpaceWizards.RsiLib.DMI.Metadata.Metadata;
using DmiVersion = SpaceWizards.RsiLib.DMI.Metadata.Version;

namespace SpaceWizards.RsiLib.Tests.DMI;

[TestFixture]
[TestOf(typeof(DmiState))]
public class DmiStateTests
{
    [Test]
    // 2 frames: nothing in between to play on the way back
    [TestCase(1, 1)]
    [TestCase(2, 2)]
    [TestCase(3, 4)]
    [TestCase(4, 6)]
    public void GetPlayedFramesTest(int frames, int expected)
    {
        Assert.Multiple(() =>
        {
            Assert.That(DmiState.GetPlayedFrames(frames, true), Is.EqualTo(expected));
            Assert.That(DmiState.GetPlayedFrames(frames, false), Is.EqualTo(frames));
        });
    }

    [Test]
    // 3 frames
    [TestCase(3, 4, 1)]

    // 4 frames
    [TestCase(4, 6, 2)]
    [TestCase(5, 6, 1)]

    // 5 frames
    [TestCase(5, 8, 3)]
    [TestCase(6, 8, 2)]
    [TestCase(7, 8, 1)]
    public void GetRewindIndexTest(int currentFrame, int totalFrames, int expectedIndex)
    {
        var rewindIndex = DmiState.GetRewindIndex(currentFrame, totalFrames);
        Assert.That(rewindIndex, Is.EqualTo(expectedIndex));
    }

    /// <summary>
    /// Frame order checked against BYOND which plays 3 rewinding frames as 1, 2, 3, 2, 1, 2...
    /// </summary>
    [Test]
    [TestCase(1, new[] { 1 })]
    [TestCase(2, new[] { 1, 2 })]
    [TestCase(3, new[] { 1, 2, 3, 2 })]
    [TestCase(4, new[] { 1, 2, 3, 4, 3, 2 })]
    public void RewindImportTest(int frames, int[] expected)
    {
        const int directions = (int) DirectionType.Cardinal;

        using var image = new Image<Rgba32>(frames * directions, 1);
        for (var frame = 0; frame < frames; frame++)
        {
            for (var direction = 0; direction < directions; direction++)
            {
                image[frame * directions + direction, 0] = new Rgba32((byte) (frame + 1), (byte) direction, 0);
            }
        }

        var delays = Enumerable.Range(1, frames).Select(x => (float) x).ToList();
        var state = new DmiState("test", DirectionType.Cardinal, frames, delays, true);
        var rsi = new DmiMetadata(new DmiVersion(4, 1, 1), new List<DmiState> { state }).ToRsi(image);
        var result = rsi.States.Single();

        Assert.Multiple(() =>
        {
            for (var direction = 0; direction < directions; direction++)
            {
                Assert.That(result.Delays![direction], Is.EqualTo(expected.Select(x => (float) x)));

                for (var i = 0; i < expected.Length; i++)
                {
                    var pixel = result.Frames[direction, i]![0, 0];
                    Assert.That((pixel.R, pixel.G), Is.EqualTo(((byte) expected[i], (byte) direction)));
                }
            }
        });
    }
}
