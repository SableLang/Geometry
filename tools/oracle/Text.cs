// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;

namespace Geometry.Oracle;

/// <summary>
///     How a record is spelled, which every reader in Sable holds to: the header, a number, a list and a shape's
///     name. Each is written here and nowhere else (#288).
/// </summary>
static class Text {
    /// <summary>The first line of every file.</summary>
    public static string Header(string commit) => $"# Vixen {commit}: written by tools/oracle; regenerate, do not edit.\n";

    /// <summary>A file's text, begun with its header.</summary>
    public static StringBuilder Begin(string commit) => new(Header(commit));

    public static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    public static string Int(long value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>The three numbers of a vector, a space between them if nothing else is asked for.</summary>
    public static string Vector(Vector3 value, char separator = ' ') => $"{Float(value.X)}{separator}{Float(value.Y)}{separator}{Float(value.Z)}";

    /// <summary>A keyword and its integers, on a line.</summary>
    public static void Line(StringBuilder text, string keyword, IEnumerable<int> values) => Line(text, keyword, values.Select(static value => Int(value)));

    /// <summary>A keyword and its values, on a line.</summary>
    public static void Line(StringBuilder text, string keyword, params IEnumerable<string> values) {
        text.Append(keyword);

        foreach (var value in values) {
            text.Append(' ').Append(value);
        }

        text.Append('\n');
    }

    /// <summary><c>ShapeKind.DoorFrame</c> is <c>door-frame</c>.</summary>
    public static string Name(ShapeKind kind) =>
        string.Concat(kind.ToString().Select(static (c, at) => at > 0 && char.IsUpper(c) ? "-" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
}
