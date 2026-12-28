using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using JetBrains.Annotations;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Png.Chunks;
using SixLabors.ImageSharp.PixelFormats;
using SpaceWizards.RsiLib.RSI;

namespace SpaceWizards.RsiLib.DMI;

[PublicAPI]
public static class DmiWriter
{
    /// <summary>
    ///     Saves an RSI as a .dmi file.
    ///     DMI has the same delays for every direction so states with different ones may get more frames.
    ///     The license, copyright and flags aren't saved as DMI has no place for them.
    /// </summary>
    public static void Save(Rsi rsi, Stream stream)
    {
        var size = rsi.Size;
        var animations = rsi.States.Select(RsiAnimation.Create).ToList();

        // Unlike in RSI every direction of a frame comes before the next frame
        var images = animations.SelectMany(a => a.Frames).SelectMany(f => f).ToList();
        var columns = Math.Max((int) Math.Ceiling(Math.Sqrt(images.Count)), 1);
        var rows = Math.Max((images.Count + columns - 1) / columns, 1);

        using var sheet = new Image<Rgba32>(size.X * columns, size.Y * rows);
        for (var i = 0; i < images.Count; i++)
        {
            images[i]?.CopyTo(sheet, i % columns * size.X, i / columns * size.Y, size);
        }

        var description = new StringBuilder();
        description.Append("# BEGIN DMI\n");
        description.Append("version = 4.0\n");
        description.Append($"\twidth = {size.X}\n");
        description.Append($"\theight = {size.Y}\n");

        for (var i = 0; i < animations.Count; i++)
        {
            var state = rsi.States[i];
            var delays = animations[i].Delays;
            var name = state.Name.Replace("\\", "\\\\").Replace("\"", "\\\"");

            description.Append($"state = \"{name}\"\n");
            description.Append($"\tdirs = {(int) state.Directions}\n");
            description.Append($"\tframes = {delays.Count}\n");

            if (delays.Count > 1)
            {
                // In tenths of a second
                var tenths = delays.Select(d => Math.Round(d * 10, 3).ToString(CultureInfo.InvariantCulture));
                description.Append($"\tdelay = {string.Join(',', tenths)}\n");
            }
        }

        description.Append("# END DMI\n");

        var metadata = sheet.Metadata.GetPngMetadata();
        metadata.TextData.Add(new PngTextData("Description", description.ToString(), string.Empty, string.Empty));

        // BYOND always compresses the text
        sheet.Save(stream, new PngEncoder { TextCompressionThreshold = 0, ColorType = PngColorType.RgbWithAlpha });
    }
}
