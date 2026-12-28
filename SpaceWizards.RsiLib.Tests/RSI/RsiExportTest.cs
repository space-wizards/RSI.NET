using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SpaceWizards.RsiLib.Directions;
using SpaceWizards.RsiLib.DMI;
using SpaceWizards.RsiLib.DMI.Metadata;
using SpaceWizards.RsiLib.RSI;

namespace SpaceWizards.RsiLib.Tests.RSI;

[TestFixture]
[TestOf(typeof(DmiWriter))]
public class RsiExportTest
{
    private static readonly RsiSize Size = new(32, 32);

    [Test]
    public void DmiRoundTripTest()
    {
        var animated = CreateState("animated", new[] { 0.1f, 0.25f, 1 }, new[] { 0.1f, 0.25f, 1 }, new[] { 0.1f, 0.25f, 1 }, new[] { 0.1f, 0.25f, 1 });
        var loaded = SaveAndLoadDmi(CreateState("first", new[] { 1f }), animated, CreateState("last", new[] { 1f }));

        Assert.That(loaded.Size, Is.EqualTo(Size));
        Assert.That(loaded.States.Select(s => s.Name), Is.EqualTo(new[] { "first", "animated", "last" }));
        Assert.That(Describe(loaded.States[0]), Is.EqualTo("0"));
        Assert.That(Describe(loaded.States[1]), Is.EqualTo("0 1 2,10 11 12,20 21 22,30 31 32"));
        Assert.That(loaded.States[1].Delays, Is.All.EqualTo(new[] { 0.1f, 0.25f, 1 }));
        Assert.That(Describe(loaded.States[2]), Is.EqualTo("0"));
    }

    [Test]
    public void DmiDifferentDelaysTest()
    {
        var state = CreateState(
            "state",
            new[] { 0.2f, 0.2f },
            new[] { 0.1f, 0.3f },
            // Repeats while the others play once
            new[] { 0.1f, 0.1f },
            // Doesn't change
            new[] { 5f, 0 });

        var loaded = SaveAndLoadDmi(state).States.Single();
        Assert.That(Describe(loaded), Is.EqualTo("0 0 1 1,10 11 11 11,20 21 20 21,30 30 30 30"));
        Assert.That(loaded.Delays, Is.All.EqualTo(new[] { 0.1f, 0.1f, 0.1f, 0.1f }).Within(0.0001f));
    }

    [Test]
    public void DmiDescriptionTest()
    {
        using var stream = new MemoryStream();
        DmiWriter.Save(new Rsi(states: new List<RsiState> { new() { Name = "a \"b\" \\" } }), stream);

        // Compressed text, as BYOND writes
        Assert.That(Encoding.Latin1.GetString(stream.ToArray()), Does.Contain("zTXtDescription\0"));

        stream.Position = 0;
        var text = Image.Identify(stream).Metadata.GetPngMetadata().TextData.Single();
        Assert.That(text.Value, Is.EqualTo(
            "# BEGIN DMI\nversion = 4.0\n\twidth = 32\n\theight = 32\n" +
            "state = \"a \\\"b\\\" \\\\\"\n\tdirs = 1\n\tframes = 1\n# END DMI\n"));
    }

    [Test]
    public void EmptyDmiTest()
    {
        Assert.That(SaveAndLoadDmi().States, Is.Empty);
    }

    [Test]
    public void GifTest()
    {
        var state = CreateState("state", new[] { 0.1f, 0.25f }, new[] { 0.1f, 0.25f }, new[] { 0.1f, 0.25f }, new[] { 0.1f, 0.25f });
        state.Frames[1, 1] = new Image<Rgba32>(32, 32);

        using var stream = new MemoryStream();
        using (var gif = state.ToGif(Size))
        {
            gif.SaveAsGif(stream);
        }

        stream.Position = 0;
        using var loaded = Image.Load<Rgba32>(stream);
        Assert.That((loaded.Width, loaded.Height, loaded.Frames.Count), Is.EqualTo((128, 32, 2)));
        Assert.That(loaded.Frames.Select(f => f.Metadata.GetGifMetadata().FrameDelay), Is.EqualTo(new[] { 10, 25 }));
        Assert.That(loaded.Metadata.GetGifMetadata().RepeatCount, Is.Zero);
        Assert.That(loaded.Frames[0][40, 5].R, Is.EqualTo(10));
        Assert.That(loaded.Frames[1][40, 5].A, Is.Zero);
        Assert.That(loaded.Frames[1][100, 5].R, Is.EqualTo(31));
    }

    private static Rsi SaveAndLoadDmi(params RsiState[] states)
    {
        using var stream = new MemoryStream();
        DmiWriter.Save(new Rsi(Rsi.CurrentRsiVersion, Size, states.ToList()), stream);

        stream.Position = 0;
        Assert.That(new MetadataParser().TryGetFileMetadata(stream, out var metadata, out _), Is.True);

        stream.Position = 0;
        using var image = Image.Load<Rgba32>(stream);
        return metadata!.ToRsi(image);
    }

    private static string Describe(RsiState state)
    {
        return string.Join(",", Enumerable.Range(0, (int) state.Directions).Select(direction =>
            string.Join(" ", Enumerable.Range(0, state.DelayLength).Select(frame => state.Frames[direction, frame]![3, 4].R))));
    }

    /// <summary>
    ///     Creates a state where the red of each frame is its direction times 10, plus its index.
    /// </summary>
    private static RsiState CreateState(string name, params float[][] delays)
    {
        var state = new RsiState(name, (DirectionType) delays.Length, delays.Select(d => d.ToList()).ToList(), frames: null);
        for (var direction = 0; direction < delays.Length; direction++)
        {
            for (var frame = 0; frame < delays[direction].Length; frame++)
            {
                state.Frames[direction, frame] = new Image<Rgba32>(32, 32, new Rgba32((byte) (direction * 10 + frame), 0, 0));
            }
        }

        return state;
    }
}
