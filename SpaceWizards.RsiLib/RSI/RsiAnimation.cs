using System;
using System.Collections.Generic;
using System.Linq;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace SpaceWizards.RsiLib.RSI;

/// <summary>
///     An animation of a state where every direction changes frames at the same time,
///     for formats that can't have different delays for each direction as RSI does.
/// </summary>
internal sealed class RsiAnimation
{
    // Changes closer together than this many seconds are the same one, after adding up delays in different ways
    private const double Tolerance = 0.0001;

    private RsiAnimation(List<double> delays, List<Image<Rgba32>?[]> frames)
    {
        Delays = delays;
        Frames = frames;
    }

    /// <summary>
    ///     How long each frame shows for, in seconds.
    /// </summary>
    public List<double> Delays { get; }

    /// <summary>
    ///     The image that each direction shows in each frame.
    /// </summary>
    public List<Image<Rgba32>?[]> Frames { get; }

    public static RsiAnimation Create(RsiState state)
    {
        var directions = Enumerable.Range(0, (int) state.Directions)
            .Select(d => GetDelays(state, d))
            .ToList();

        // Usually nothing has to change
        if (directions.All(d => d.SequenceEqual(directions[0])))
        {
            return new RsiAnimation(
                directions[0].Select(d => (double) d).ToList(),
                Enumerable.Range(0, directions[0].Count).Select(f => GetImages(state, _ => f)).ToList());
        }

        // The other directions repeat until the longest one is done, and may be cut short by it
        var animated = directions.Where(d => d.Count(delay => delay > 0) > 1).ToList();
        if (animated.Count == 0)
        {
            return new RsiAnimation(
                new List<double> { directions[0][0] },
                new List<Image<Rgba32>?[]> { GetImages(state, d => GetFrame(directions[d], 0)) });
        }

        var length = animated.Max(GetLength);
        var changes = new List<double> { 0, length };
        foreach (var direction in animated)
        {
            for (var time = 0d; time < length;)
            {
                foreach (var delay in direction)
                {
                    time += Math.Max(delay, 0);

                    if (time < length)
                        changes.Add(time);
                }
            }
        }

        changes.Sort();

        var delays = new List<double>();
        var frames = new List<Image<Rgba32>?[]>();
        var start = 0d;
        foreach (var end in changes)
        {
            if (end - start < Tolerance)
                continue;

            var middle = (start + end) / 2;
            delays.Add(end - start);
            frames.Add(GetImages(state, d => GetFrame(directions[d], middle)));
            start = end;
        }

        return new RsiAnimation(delays, frames);
    }

    private static List<float> GetDelays(RsiState state, int direction)
    {
        return state.Delays?.Count > direction && state.Delays[direction].Count > 0
            ? state.Delays[direction]
            : new List<float> { 1 };
    }

    private static Image<Rgba32>?[] GetImages(RsiState state, Func<int, int> getFrame)
    {
        return Enumerable.Range(0, (int) state.Directions)
            .Select(d => state.Frames[d, getFrame(d)])
            .ToArray();
    }

    private static double GetLength(List<float> delays)
    {
        return delays.Sum(d => Math.Max((double) d, 0));
    }

    /// <summary>
    ///     Gets the frame showing at a time. Those without a delay are skipped.
    /// </summary>
    private static int GetFrame(List<float> delays, double time)
    {
        var length = GetLength(delays);
        if (length <= 0)
            return 0;

        time %= length;
        for (var i = 0; i < delays.Count; i++)
        {
            if (time < delays[i])
                return i;

            time -= Math.Max(delays[i], 0);
        }

        return delays.FindLastIndex(d => d > 0);
    }
}
