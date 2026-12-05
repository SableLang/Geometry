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
| `distance-fields/{name}.txt` | `MeshDistanceFieldBaker.Bake` of the meshes of Vixen's distance-field tests (`Shapes.cs`: the box at 24 and 16, the 32 × 64 sphere at 20 and 32, the 16 × 24 sphere at 16, the open box at 24, the lone quad at 12 with 64 rays at thresholds a half and a quarter, the flat quad at 8, the 2 × 0.25 × 0.25 box at 32): the soup (`position`, `triangle`), `settings`, and the field's `bounds`, `resolution` and one `row` of X samples for each Y and Z, in `tools/oracle/DistanceFields.cs`' own format | `MeshDistanceFieldBakerTests`, `DistanceFieldShapesTests` (#44) |
| `mikk/{name}.txt` | The seven `MikkFixtures` soups with their normals and texture coordinates; the three Awkward ones (seeds 7, 64, 274) are the only source of those soups, as .NET's `Random` made them | `MikkSoup.awkward(seed:)`, `MikkSoupTests`; #21 |
| `mikk/known-values.txt` | Vixen's `MikkTSpaceKnownValues.txt`, copied as it is | `MikkSoupTests`; #21 |
| `mikk-tangents/tangents.txt` | What Vixen's C# `MikkTSpace.Generate` gave for the seven Mikk soups and three more, bit for bit, in the known values' layout (`NAME COUNT`, then `x y z w` per corner, floats as `"R"`) | `MikkTSpaceTests` (#21) |
| `mikk-tangents/{name}.txt` | The three more: the plane with a triangle of no area (`plane-degenerate`), one triangle of three identical points (`identical`), and a cone's fan of 256 triangles round its apex (`pole-256`), with their normals and texture coordinates | `MikkTSpaceTests` (#21) |
| `boolean/cases.txt`, `boolean/cuts.txt`, `boolean/pairs-0.txt` | The boolean cases (#20, `tools/oracle/Boolean.cs`): a thousand box pairs drawn by `Random(1)` on `Generators.operand(span: 4)`'s grid, each united, subtracted and intersected, and every shape cut nine ways (along x, y, z and a tilted normal through its bounds' centre, each half capped, and y uncapped), with the volume of each result (`cases.txt`, read by `BooleanCase`); the cuts' meshes and the first hundred pairs' | `MeshBooleanTests`, `BooleanCaseTests` |
| `simplifier/{name}.txt` | `MeshSimplifier.Simplify` on the sphere (3 subdivisions; to a quarter, an eighth, and twice to a half with the first pass's error carried in), the 12-cell grid (boundary locked, and free), the seamed strip and a seamed 16×8 cylinder (free, and boundary locked): the input, `Topology`'s weld, seams and locked boundary, the target, and the result's corners, error and updates, in `tools/oracle/Simplifier.cs`' own format | `MeshSimplifierTests`, `ClusterShapesTests` (#22) |
| `clusters/{name}.txt` | `Topology.BuildTriangleGraph` and `GraphPartitioner.Partition` into 2, 3, 5, 7, 8, 13, 16 and 40 parts (#55, `tools/oracle/Clusters.cs`' own format): of the 8- and 16-cell grids, the spheres of 2 and 3 subdivisions, the 2-subdivision sphere as a soup and a fold with a fin and doubly shared pairs (positions, corners, weld, graph, partitions); and, graphs `FromPairs` built, of the 16, 20 and 24 lattices, two disjoint squares, a path of 5, 6 nodes with no edges and the 3-subdivision sphere's 40 clusters weighted by shared edges (graph, partitions) | `GraphPartitionerTests` |
| `cluster-dag/{name}.txt` | `MeshletBuilder.Build` (#56, `tools/oracle/ClusterDag.cs`' own format), sequential: of the spheres of 3 and 4 subdivisions and the 24-cell grid at the default settings, the seamed strip in clusters of 4 and groups of 2, and the seamed 16 × 8 cylinder in clusters of 16, groups of 4 and a fallback of 100 (settings, positions, texture coordinates, indices; every meshlet's fields, every group, the shared vertex and triangle arrays, the roots, the level count and the fallback) | `MeshletBuilderTests` |
| `cluster-cut/{name}.txt`, `cluster-cut/pixels.txt` | `MeshletCut.SelectByError`, both overloads (#57, `tools/oracle/ClusterCut.cs`' own format), on the DAGs of `cluster-dag` (each meshlet's error, parent error and level, each group's error and parents, the roots): the cut at the 21 thresholds of `MeshletCutTests.cs:156`, at 0 and at `float.MaxValue`; the residency overload with one page per cluster, everything resident at the 21 thresholds, only the roots, nothing and the first level-0 cluster missing at 0 and at the largest group error, and resident from each level up at 0. And `PixelError` and `ErrorForPixels` each over a grid of 560 inputs | `MeshletCutTests` |
| `navigation/{name}.txt` | The navmesh bake's first stages (#46, `tools/oracle/Navigation.cs`; `Heightfield` and `CompactHeightfield` are internal to Vixen and reached by reflection) on the navigation fixtures small enough to commit: the 3, 10 and 20 m floors, the steep wall, the floor and box (at 0.3 and at 0.2 m cells), the doughnut, the 0.4 and 2.5 m steps, a 10 m floor under a carving cylinder, a water box and a concave footprint (`volume-small`), and tiles (1, 1) and (0, 0) of 32 cells of the 40 m pillared room: the inputs (settings, the field's volume, the soup, the volumes), the slope test's areas, the solid field after rasterising and after each filter, and the compact field after it is built, carved, eroded and painted, with its distance field, in `NavStageOracle`'s format | `HeightfieldTests`, `CompactHeightfieldTests`, `NavAreaVolumeTests`, `NavStageOracleTests` |
| `test-shapes/{name}.txt` | `TestShapes.Tube()`, `Grid()` and `Box()` of Vixen's tests | `TestShapesTests`, `ComparisonsTests` |
| `topology/{name}.txt` | Every `MeshTopology` walk from every seed (#15, `tools/oracle/TopologyWalks.cs`) of every shape as built and as welded, the three `TestShapes` and the welded Awkward soup of seed 7: loops, rings and boundary loops from every edge, coplanar regions and shells from every face (a shell as its length and FNV-1a hash), and every group | `MeshTopologyTests` |
| `operations/{name}.txt`, `operations/{name}-meshes.txt` | The modelling verbs (#17, `tools/oracle/Operations.cs`) on the three `TestShapes` and every shape but the four large ones: extrude, inset, bevel, loop cut, subdivide, bridge, fill and flip, twenty-one cases each: the manifest of cases and what each verb gave (`case`, `made`, `unresolved`), and the meshes, the input with face 0 deleted (`holed`) and each result, without triangles | `MeshOperationsTests` |
| `surfaces/{name}.txt` | `MeshSurfaces` (#19, `tools/oracle/Surfaces.cs`) on every shape but the four large ones, as built and as welded, and the three `TestShapes`: the coordinates of each projection, the transform and the fit (`soup` of `texcoord`s), and the faces and corner normals as built and after auto-smooth at four angles (`mesh` of `face`s and `normal`s) | `MeshSurfacesTests` |
| `cleanup/{name}.txt`, `cleanup/{name}-meshes.txt` | The rest of `MeshOperations` (#18, `tools/oracle/Cleanup.cs`) on the same inputs as `operations/`: knife (five strokes, two of them refused), weld (three), merge by distance (fine and coarse), dissolve (one edge, several), delete, stitch (as it is, and with positions added on edges, two coincident), compact (as it is, and after a delete), detach (moved, copied) and append (onto itself, into an empty mesh), twenty-one cases each: the manifest (`case`, `cut`, `add`, `made`) and the meshes, each result and a detach's taken mesh (`NAME-taken`), without triangles | `MeshOperationsTests` |
| `remeshing/{kind}.txt` | The remesher's foundation (#35, `tools/oracle/Remeshing.cs`, Vixen's `ManifoldMesh.cs`, `TriangleSoup.cs`, `ScaleSafe.cs` and `SurfaceProjector.cs` compiled into the exporter) on every shape but the four large ones: `TriangleSoup.From`'s soup, `ManifoldMesh.Build`'s twins, rings, outgoing half-edges, boundary flags, vertex normals, tangents, triangle normals, defects, area and diagonal, and what `SurfaceProjector.Project` gave for 100 seeded queries, in `OracleView`'s format | `ManifoldMeshTests`, `TriangleSoupTests`, `SurfaceProjectorTests`, `OracleViewTests` |
| `conditioning/{name}.txt`, `conditioning/reports.txt` | `MeshConditioner.Condition` (#36, `tools/oracle/Conditioning.cs`, with Vixen's `MeshConditioner.cs`, `IsotropicRemesh.cs`, `VoxelShrinkwrap.cs`, `WindingNumberField.cs` and `BrokenMeshes.cs` compiled into the exporter) of every `BrokenMeshes` entry and the default sphere without faces 40 and 200 (`two-holes`): the input (`mesh source`), and the conditioned mesh with no pre-remesh round (`mesh bare`) and with holes of up to 0.3 filled too (`mesh filled`); and each report (`report NAME CASE` and 13 integers, read by `OracleConditioning`) for those two cases, the defaults (`default`) and, for `self-intersecting`, the shrinkwrap | `MeshConditionerTests`, `BrokenMeshesTests`, `OracleConditioningTests` |
| `baking/{target}.txt`, `baking/{target}-{width}x{rows}.txt` | The bake's texel layout (#29, `tools/oracle/Baking.cs`; Vixen's internal `BakeCharts.Build` reached by reflection) on #53's targets, the unwrapped icosphere of 3 subdivisions (`sphere`) and the hard box (`hard-box`): the target (`mesh target`), and at 256² (and the box at 256 × 128 too) the atlas (`atlas WIDTH ROWS TRIANGLES`), every row's owners and others run-length encoded (`owners Y VALUE COUNT ...`, `others Y ...`; unclaimed is `int.MaxValue`, no other `-1`) and the row flags (`rows`), in that file's own format | `BakeChartsTests` |

Not committed: the clamp sweep for #16 (every kind at its default size
times 1e-3 and 1e3, and at 3, 16 and 256 sides; 1.7 MB) is written by the
same command to `tools/oracle/data/shapes/`, which is git-ignored; so are
the other nine hundred boolean pairs (`boolean/pairs-1.txt` to `pairs-9.txt`)
and the two 256-sided cylinders' union, difference and intersection
(`boolean/deep.txt`), read by `MeshBooleanTests`' nightly tests; the
sphere, capsule, torus and pipe's `operations/` files (1.1 MB) and their
`cleanup/` files (1.1 MB), read by `MeshOperationsTests`' nightly tests;
and their `surfaces/` files, as built and as welded, with the welded Awkward
soup of seed 7's (3.6 MB), read by `MeshSurfacesTests`' nightly test;
and the sphere, capsule, torus and pipe's `remeshing/` files with every
shape's 10 000 projected queries, `remeshing/{kind}-queries.txt` (7 MB),
read by the nightly tests of `ManifoldMeshTests`, `TriangleSoupTests` and
`SurfaceProjectorTests`; and the larger navigation fixtures'
`navigation/` files (24 MB: the divided room, the terrain hill, the island,
the zipline floors, NavAreaVolumeTests' four volumes on its 20 m room and
the tile cache's obstacles on its corridor level, the pillared room whole,
the ring of 48 blocks, the asset level, the corridor level, and the
benchmark level at 40 and 80 m with 0.2 and 0.3 m cells), read by the
nightly tests of `HeightfieldTests` and `CompactHeightfieldTests`; and
the bake's texel layout at 1024² for the icosphere and the hard box, and the
band of 256 × 128 (`baking/band.txt`, 27 MB) at 256² and 1024²
(`baking/`, 34 MB in all), read by `BakeChartsTests`' nightly test and
`benches/BakeChartsBench.sb`.
