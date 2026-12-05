# What the C# Vixen made of the test inputs

Written by `tools/oracle` from Vixen commit
`7d70c4fcb6131c41df8d08b95bbdaebebbe527c0` (an unmodified checkout: the
exporter refuses one with changes under `Core/`). Regenerate rather than
edit, from the repository root:

```bash
tools/oracle/export.sh --vixen ~/Projects/Vixen
```

Two runs write the same bytes. The format is `Geometry.Testing`'s
`OracleData` (one record per line; floats as C#'s `float.ToString("R")`);
`Geometry.Testing.OracleData.read` reads a file.

| Files | What | Read by |
|---|---|---|
| `shapes/{kind}.txt` | Every `ShapeKind` at `ShapeParameters.Default`: the shape (`mesh shape`: positions, faces, groups, `Triangulate()`, `Validate()`), its triangulation as a soup with the weld's remap (`soup triangles`), and the mesh `FromTriangles` welds from it (`mesh welded`) | `EditMeshTests` (#14); #16 |
| `welds/{name}.txt` | `FromTriangles` of `cubeSoup`, `faceted(16,16)`, `flat(8,8)` and the seven Mikk soups: the soup with the weld's remap (`soup soup`) and the welded mesh (`mesh welded`) | `EditMeshTests` (#14), `TestShapesTests`, `OracleDataTests`, `OracleSoupTests` |
| `mikk/{name}.txt` | The seven `MikkFixtures` soups with their normals and texture coordinates; the three Awkward ones (seeds 7, 64, 274) are the only source of those soups, as .NET's `Random` made them | `MikkSoup.awkward(seed:)`, `MikkSoupTests`; #21 |
| `mikk/known-values.txt` | Vixen's `MikkTSpaceKnownValues.txt`, copied as it is | `MikkSoupTests`; #21 |
| `mikk-tangents/tangents.txt` | What Vixen's C# `MikkTSpace.Generate` gave for the seven Mikk soups and three more, bit for bit, in the known values' layout (`NAME COUNT`, then `x y z w` per corner, floats as `"R"`) | `MikkTSpaceTests` (#21) |
| `mikk-tangents/{name}.txt` | The three more: the plane with a triangle of no area (`plane-degenerate`), one triangle of three identical points (`identical`), and a cone's fan of 256 triangles round its apex (`pole-256`), with their normals and texture coordinates | `MikkTSpaceTests` (#21) |
| `boolean/cases.txt`, `boolean/cuts.txt`, `boolean/pairs-0.txt` | The boolean cases (#20, `tools/oracle/Boolean.cs`): a thousand box pairs drawn by `Random(1)` on `Generators.operand(span: 4)`'s grid, each united, subtracted and intersected, and every shape cut nine ways (along x, y, z and a tilted normal through its bounds' centre, each half capped, and y uncapped), with the volume of each result (`cases.txt`, read by `BooleanCase`); the cuts' meshes and the first hundred pairs' | `MeshBooleanTests`, `BooleanCaseTests` |
| `simplifier/{name}.txt` | `MeshSimplifier.Simplify` on the sphere (3 subdivisions; to a quarter, an eighth, and twice to a half with the first pass's error carried in), the 12-cell grid (boundary locked, and free), the seamed strip and a seamed 16×8 cylinder (free, and boundary locked): the input, `Topology`'s weld, seams and locked boundary, the target, and the result's corners, error and updates, in `tools/oracle/Simplifier.cs`' own format | `MeshSimplifierTests`, `ClusterShapesTests` (#22) |
| `test-shapes/{name}.txt` | `TestShapes.Tube()`, `Grid()` and `Box()` of Vixen's tests | `TestShapesTests`, `ComparisonsTests` |
| `topology/{name}.txt` | Every `MeshTopology` walk from every seed (#15, `tools/oracle/TopologyWalks.cs`) of every shape as built and as welded, the three `TestShapes` and the welded Awkward soup of seed 7: loops, rings and boundary loops from every edge, coplanar regions and shells from every face (a shell as its length and FNV-1a hash), and every group | `MeshTopologyTests` |

Not committed: the clamp sweep for #16 (every kind at its default size
times 1e-3 and 1e3, and at 3, 16 and 256 sides; 1.7 MB) is written by the
same command to `tools/oracle/data/shapes/`, which is git-ignored; so are
the other nine hundred boolean pairs (`boolean/pairs-1.txt` to `pairs-9.txt`)
and the two 256-sided cylinders' union, difference and intersection
(`boolean/deep.txt`), read by `MeshBooleanTests`' nightly tests.
