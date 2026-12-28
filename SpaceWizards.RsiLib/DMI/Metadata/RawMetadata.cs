using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using SpaceWizards.RsiLib.Directions;

namespace SpaceWizards.RsiLib.DMI.Metadata;

public class RawMetadata
{
    public RawMetadata(string metadata)
    {
        Lines = metadata.Split("\n", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToImmutableArray();
    }

    private ImmutableArray<string> Lines { get; }

    private int Index { get; set; }

    private bool IsComment(string line)
    {
        return line.StartsWith("#");
    }

    public bool Next()
    {
        if (Index + 1 >= Lines.Length)
        {
            return false;
        }

        Index++;
        return true;
    }

    private string Current()
    {
        return Lines[Index].Trim();
    }

    private (string key, string value)? Tuple()
    {
        var current = Current();

        if (IsComment(current))
        {
            return null;
        }

        var split = current.Split('=', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return (split[0].Trim('"'), Unquote(split[1]));
    }

    /// <summary>
    ///     Removes the quotes around a value, and the backslashes that BYOND puts before any quotes and backslashes in it.
    /// </summary>
    private static string Unquote(string value)
    {
        if (value.Length < 2 || !value.StartsWith('"') || !value.EndsWith('"'))
            return value;

        var unquoted = new StringBuilder();
        for (var i = 1; i < value.Length - 1; i++)
        {
            if (value[i] == '\\' && i + 1 < value.Length - 1)
                i++;

            unquoted.Append(value[i]);
        }

        return unquoted.ToString();
    }

    private bool TryTuple([NotNullWhen(true)] out string? key, [NotNullWhen(true)] out string? value)
    {
        var tuple = Tuple();

        if (tuple == null)
        {
            key = null;
            value = null;
            return false;
        }

        key = tuple.Value.key;
        value = tuple.Value.value;
        return true;
    }

    public bool TryVersion([NotNullWhen(true)] out Version? version)
    {
        if (!TryTuple(out var versionKey, out var versionValue) || versionKey != "version")
        {
            version = null;
            return false;
        }

        if (!double.TryParse(versionValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var versionNumber))
        {
            version = null;
            return false;
        }

        version = new Version(versionNumber);

        while (Next())
        {
            if (!TryTuple(out var key, out var value))
            {
                break;
            }

            switch (key)
            {
                case "width":
                    if (!int.TryParse(value, out var width))
                    {
                        continue;
                    }

                    version = version with {Width = width};
                    break;
                case "height":
                    if (!int.TryParse(value, out var height))
                    {
                        continue;
                    }

                    version = version with {Height = height};
                    break;
                default:
                    return true;
            }
        }

        if (!version.Valid())
        {
            version = null;
            return false;
        }

        return true;
    }

    public bool TryState([NotNullWhen(true)] out DmiState? state)
    {
        if (!TryTuple(out var stateKey, out var stateName) ||
            stateKey != "state")
        {
            state = null;
            return false;
        }

        state = new DmiState(stateName);

        while (Next())
        {
            if (!TryTuple(out var key, out var value))
            {
                break;
            }

            switch (key)
            {
                case "dirs":
                    if (!int.TryParse(value, out var dirsInt))
                    {
                        continue;
                    }

                    var dirs = (DirectionType) dirsInt;

                    if (!Enum.IsDefined(dirs))
                    {
                        continue;
                    }

                    state = state with {Directions = dirs};
                    break;
                case "frames":
                    if (!int.TryParse(value, out var frames))
                    {
                        continue;
                    }

                    state = state with {Frames = frames};
                    break;
                case "delay":
                    var delayString = value.Split(",");
                    var delays = new List<float>();

                    foreach (var delay in delayString)
                    {
                        if (!float.TryParse(delay, NumberStyles.Any, CultureInfo.InvariantCulture, out var delayNumber))
                        {
                            continue;
                        }

                        delayNumber /= 10f;

                        delays.Add(delayNumber);
                    }

                    state = state with {Delay = delays};
                    break;
                case "rewind":
                    state = state with {Rewind = true};
                    break;
                case "movement":
                    state = state with {Movement = value != "0"};
                    break;
            }

            if (key == "state")
            {
                Index--;
                break;
            }
        }

        // A dmi state may specify how many frames it has but not their delays.
        // This means a default of 0.1
        if (state is { Frames: > 1, Delay: null })
        {
            var delay = new List<float>();
            for (var i = 0; i < state.Frames; i++)
            {
                delay.Add(0.1f);
            }

            state = state with { Delay = delay };
        }

        // A dmi state may have more delays specified than its frame count
        // In this case extra delays must be dropped
        if (state.Delay?.Count > state.Frames)
        {
            state.Delay.RemoveRange(state.Frames, state.Delay.Count - state.Frames);
        }

        // It may also have less, the rest then have the default
        while (state.Delay?.Count < state.Frames)
        {
            state.Delay.Add(0.1f);
        }

        return true;
    }
}
