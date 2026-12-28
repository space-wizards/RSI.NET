using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Png.Chunks;
using SixLabors.ImageSharp.PixelFormats;
using SpaceWizards.RsiLib.DMI.Metadata;
using SpaceWizards.RsiLib.RSI;

namespace SpaceWizards.RsiLib.Tests.DMI;

[TestFixture]
[TestOf(typeof(MetadataParser))]
public sealed class DmiImportTest
{
    [Test]
    public void SameNameTest()
    {
        using var rsi = Import("""
            state = "mob"
                dirs = 1
                frames = 1
            state = "mob"
                dirs = 1
                frames = 1
                movement = 1
            state = "Mob"
                dirs = 1
                frames = 1
            state = "mob"
                dirs = 1
                frames = 1
                movement = 1
            state = "mob"
                dirs = 1
                frames = 1
            """);

        Assert.That(rsi.States.Select(s => s.Name),
            Is.EqualTo(new[] { "mob", "mob-moving", "Mob-2", "mob-moving-2", "mob-3" }));
    }

    [Test]
    public void LessDelaysThanFramesTest()
    {
        using var rsi = Import("""
            state = "a"
                dirs = 1
                frames = 4
                delay = 2,3
            state = "b"
                dirs = 1
                frames = 1
            """);

        Assert.That(rsi.States[0].Delays!.Single(), Is.EqualTo(new[] { 0.2f, 0.3f, 0.1f, 0.1f }));

        // Red is the index of the frame in the image
        Assert.That(Enumerable.Range(0, 4).Select(i => rsi.States[0].Frames[0, i]![0, 0].R), Is.EqualTo(new[] { 0, 1, 2, 3 }));
        Assert.That(rsi.States[1].Frames[0, 0]![0, 0].R, Is.EqualTo(4));
    }

    private static Rsi Import(string states)
    {
        using var image = new Image<Rgba32>(8, 1);
        for (var i = 0; i < image.Width; i++)
        {
            image[i, 0] = new Rgba32((byte) i, 0, 0);
        }

        var description = $"# BEGIN DMI\nversion = 4.0\nwidth = 1\nheight = 1\n{states}\n# END DMI";
        image.Metadata.GetPngMetadata().TextData = new List<PngTextData> { new("Description", description, "", "") };

        using var stream = new MemoryStream();
        image.SaveAsPng(stream);

        stream.Position = 0;
        Assert.That(new MetadataParser().TryGetFileMetadata(stream, out var metadata, out var error), Is.True, error?.Message);
        return metadata!.ToRsi(image);
    }
}
