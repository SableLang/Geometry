// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.Oracle;

/// <summary>
///     The remesher's foundation (#35): <c>TriangleSoup.From</c>, <c>ManifoldMesh.Build</c> and
///     <c>SurfaceProjector</c> on every shape at its defaults. The four files are internal to Vixen, so they
///     are compiled into this assembly (<c>Oracle.csproj</c>) rather than referenced; Vixen is not changed.
/// </summary>
/// <remarks>
///     <para>
///         One file per shape, <c>remeshing/{kind}.txt</c>, one record per line: the soup
///         (<c>position x y z</c> per position, then <c>triangles</c>, <c>groups</c> and <c>source</c>
///         <c>coplanarity|assigned</c>, each list on one line); the view built from it (<c>twins</c>,
///         <c>ring-starts</c>, <c>ring</c>, <c>outgoing-starts</c>, <c>outgoing</c> and <c>boundary</c> as
///         0 or 1, each on one line; <c>normal</c> and <c>tangent</c> per vertex; <c>triangle-normal</c>
///         per triangle; <c>defects</c>, <c>area</c>, <c>diagonal</c>); and <c>query qx qy qz px py pz</c>,
///         a query and what <c>Project</c> gave, for 100 queries. Floats are <c>"R"</c>.
///     </para>
///     <para>
///         The queries are drawn by xorshift32 from seed <c>0x9E3779B9 ^ kind</c>: each coordinate is
///         the bounds' centre plus <c>(u − 0.5) · 3 · size</c> per axis, <c>u</c> the top 24 bits over
///         2²⁴, so most of them fall outside the box; every twentieth is pushed two diagonals out along its
///         own offset. The sphere, capsule, torus and pipe go to the sweep, as <c>Surfaces</c>' do; so do
///         10 000 queries for every shape, <c>remeshing/{kind}-queries.txt</c>, read by the nightly test.
///     </para>
/// </remarks>
static class Remeshing {
    static readonly HashSet<ShapeKind> Large = [ShapeKind.Sphere, ShapeKind.Capsule, ShapeKind.Torus, ShapeKind.Pipe];

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        foreach (var kind in Enum.GetValues<ShapeKind>()) {
            var name = string.Concat(kind.ToString().Select(static (c, at) => at > 0 && char.IsUpper(c) ? "-" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
            var soup = TriangleSoup.From(MeshShapes.Create(kind));
            var view = ManifoldMesh.Build(soup);
            var projector = SurfaceProjector.Build([..soup.Positions], [..soup.Triangles]);
            var seed = 0x9E3779B9u ^ (uint)kind;
            var text = Header(commit);

            Soup(text, soup);
            View(text, view);
            Queries(text, projector, view.Bounds, 100, seed);
            (Large.Contains(kind) ? sweep : files)[$"remeshing/{name}.txt"] = text.ToString();

            var queries = Header(commit);

            Queries(queries, projector, view.Bounds, 10000, seed);
            sweep[$"remeshing/{name}-queries.txt"] = queries.ToString();
        }
    }

    static StringBuilder Header(string commit) => new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

    static void Soup(StringBuilder text, TriangleSoup soup) {
        foreach (var position in soup.Positions) {
            Vector(text, "position", position);
        }

        Line(text, "triangles", soup.Triangles);
        Line(text, "groups", soup.Groups);
        text.Append("source ").Append(soup.GroupSource == MeshGroupSource.Assigned ? "assigned" : "coplanarity").Append('\n');
    }

    static void View(StringBuilder text, ManifoldMesh view) {
        var twins = new List<int>();
        var ringStarts = new List<int> { 0 };
        var ring = new List<int>();
        var outgoingStarts = new List<int> { 0 };
        var outgoing = new List<int>();
        var boundary = new List<int>();

        for (var half = 0; half < view.Triangles.Length; half++) {
            twins.Add(view.Twin(half));
        }

        for (var vertex = 0; vertex < view.VertexCount; vertex++) {
            ring.AddRange(view.Ring(vertex));
            ringStarts.Add(ring.Count);
            outgoing.AddRange(view.Outgoing(vertex));
            outgoingStarts.Add(outgoing.Count);
            boundary.Add(view.IsBoundary(vertex) ? 1 : 0);
        }

        Line(text, "twins", twins);
        Line(text, "ring-starts", ringStarts);
        Line(text, "ring", ring);
        Line(text, "outgoing-starts", outgoingStarts);
        Line(text, "outgoing", outgoing);
        Line(text, "boundary", boundary);

        for (var vertex = 0; vertex < view.VertexCount; vertex++) {
            Vector(text, "normal", view.VertexNormal(vertex));
        }

        for (var vertex = 0; vertex < view.VertexCount; vertex++) {
            Vector(text, "tangent", view.Frame(vertex).Tangent);
        }

        for (var triangle = 0; triangle < view.TriangleCount; triangle++) {
            Vector(text, "triangle-normal", view.TriangleNormal(triangle));
        }

        text.Append("defects ").Append(Int(view.Defects)).Append('\n');
        text.Append("area ").Append(Float(view.Area())).Append('\n');
        text.Append("diagonal ").Append(Float(view.Diagonal)).Append('\n');
    }

    static void Queries(StringBuilder text, SurfaceProjector projector, BoundingBox bounds, int count, uint seed) {
        var state = seed;
        var centre = (bounds.Minimum + bounds.Maximum) * 0.5f;
        var size = bounds.Maximum - bounds.Minimum;
        var diagonal = size.Length();

        float Next() {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state >> 8) * (1f / 16777216f);
        }

        for (var at = 0; at < count; at++) {
            var u = new Vector3(Next(), Next(), Next());
            var offset = (u - new Vector3(0.5f)) * 3f * size;

            if (at % 20 == 19) {
                offset += Vector3.Normalize(offset) * (2f * diagonal);
            }

            var query = centre + offset;
            var point = projector.Project(query);

            text.Append("query ")
                .Append(Float(query.X)).Append(' ').Append(Float(query.Y)).Append(' ').Append(Float(query.Z)).Append(' ')
                .Append(Float(point.X)).Append(' ').Append(Float(point.Y)).Append(' ').Append(Float(point.Z)).Append('\n');
        }
    }

    static void Vector(StringBuilder text, string keyword, Vector3 value) =>
        text.Append(keyword).Append(' ').Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append(' ').Append(Float(value.Z)).Append('\n');

    static void Line(StringBuilder text, string keyword, IEnumerable<int> values) {
        text.Append(keyword);

        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }

        text.Append('\n');
    }

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
