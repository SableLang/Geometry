// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry.Remeshing;

namespace Geometry.Oracle;

/// <summary>
///     The id map's colours and the part names' keys (#33): what Vixen's public <c>MapBaker.IdColour</c>,
///     <c>PackedColour</c> and <c>IdColours</c> and <c>BakeParts.Key</c> give on fixed inputs, which the Sable
///     port holds itself to bit for bit.
/// </summary>
/// <remarks>
///     <para>
///         One file, <c>ids/colours.txt</c>: <c>idcolour ID R G B</c> for every id from −1 to 4095;
///         <c>packed ID R G B</c> for −1 and every 4099th id from 0 (all of 24 bits); for each list of ids,
///         each palette (Vixen's enum's number) and each of colours or not, <c>palette PALETTE COLOURS COUNT
///         ID ...</c> and then <c>colours R G B ...</c>, a colour an id; and <c>key NAME KEY</c> for a list of
///         part names with the usual endings, and <c>keyed NAME SUFFIXES KEY</c> with others, every string as
///         the hex of its UTF-8 (the suffixes joined by commas first). Floats are <c>float.ToString("R")</c>.
///     </para>
///     <para>
///         The lists of ids are the one Vixen's palette test uses, 0 to 63, −1 twice, none, and 300 drawn
///         from −1 to 40 by a fixed linear congruential stream.
///     </para>
/// </remarks>
static class Ids {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        for (var id = -1; id < 4096; id++) {
            Colour(text.Append("idcolour ").Append(Int(id)), MapBaker.IdColour(id)).Append('\n');
        }

        Colour(text.Append("packed -1"), MapBaker.PackedColour(-1)).Append('\n');

        for (var at = 0; at < 4096; at++) {
            var id = at * 4099;

            Colour(text.Append("packed ").Append(Int(id)), MapBaker.PackedColour(id)).Append('\n');
        }

        var stream = 12345u;
        var drawn = new int[300];

        for (var at = 0; at < drawn.Length; at++) {
            stream = stream * 1664525u + 1013904223u;
            drawn[at] = (int)(stream >> 16) % 42 - 1;
        }

        int[][] lists = [[40, 5, 9, -1, 9], [..Enumerable.Range(0, 64)], [-1, -1], [], drawn];

        foreach (var ids in lists) {
            foreach (var palette in (ReadOnlySpan<IdPalette>)[IdPalette.Random, IdPalette.HueShift, IdPalette.Grey]) {
                foreach (var colours in (ReadOnlySpan<bool>)[false, true]) {
                    text.Append("palette ").Append(Int((int)palette)).Append(' ').Append(colours ? '1' : '0').Append(' ')
                        .Append(Int(ids.Length));

                    foreach (var id in ids) {
                        text.Append(' ').Append(Int(id));
                    }

                    text.Append("\ncolours");

                    foreach (var colour in MapBaker.IdColours(ids, colours, palette)) {
                        Colour(text, colour);
                    }

                    text.Append('\n');
                }
            }
        }

        string[] names = [
            "Bolt_high", "bolt_LOW", "bolt_lo.001", "  strap_hp ", "bolt", "high", "v1.2", ".001", "bolt.", "bolt.a1",
            "_high", "nut_hi_lo", "Écrou_HIGH", "ΒΊΔΑ_Low.002", "gear_HP.12", "a.b.003", "\tpin_lp\n", "x_high.x"
        ];

        foreach (var name in names) {
            text.Append("key ").Append(Hex(name)).Append(' ').Append(Hex(BakeParts.Key(name))).Append('\n');
        }

        (string Name, string[] Suffixes)[] keyed = [
            ("Bolt_HP", ["_hp"]), ("Bolt_HP", ["_high"]), ("bolt_hipoly", ["_hipoly"]), ("bolt_high", ["_hi", "gh", " _HIGH "]),
            ("ab", ["xb", "ab", "b"]), ("Bolt_high", [""]), ("nut_low", ["_lopoly", "_low"])
        ];

        foreach (var (name, suffixes) in keyed) {
            text.Append("keyed ").Append(Hex(name)).Append(' ').Append(Hex(string.Join(",", suffixes))).Append(' ')
                .Append(Hex(BakeParts.Key(name, suffixes))).Append('\n');
        }

        files["ids/colours.txt"] = text.ToString();
    }

    static StringBuilder Colour(StringBuilder text, Vector3 colour) =>
        text.Append(' ').Append(Float(colour.X)).Append(' ').Append(Float(colour.Y)).Append(' ').Append(Float(colour.Z));

    static string Hex(string value) => value.Length == 0 ? "-" : Convert.ToHexStringLower(System.Text.Encoding.UTF8.GetBytes(value));

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
