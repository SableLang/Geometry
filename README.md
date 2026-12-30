# Geometry

Mesh processing for [Sable](https://github.com/Rikarin/Sable): build and edit
meshes, unwrap them, remesh them to quads, and bake them to texture maps,
clusters, distance fields and navmeshes. It is written in Sable alone, with no C
libraries and no dependency but the toolchain.

- **Meshes.** Parametric shapes, modeling verbs (extrude, inset, bevel, loop cut,
  bridge and more), booleans and plane cuts, simplification, tangent frames.
- **UVs.** Charting, flattening, packing, texel density, stacking, UDIM tiles.
- **Remeshing.** Any triangle mesh to an all-quad mesh that follows its features,
  with a mirror plane if you want one.
- **Baking.** Normal, displacement, ambient occlusion, bent normal, thickness,
  curvature, position and ID maps from a detailed mesh onto a light one, and
  transfer of UVs, colors and skin weights.
- **For engines.** Cluster level of detail, mesh distance fields, navmeshes.

Meshes and settings go in and arrays come out. Nothing here knows about a GPU, a
renderer or a file format, so it fits in a build tool, an editor or a game alike.

## Install

```bash
sable add geometry --git https://github.com/SableLang/Geometry
```

There is no tagged release yet, so this takes the tip of `master`; your lock file
pins the commit. The API may still change between commits.

It needs Sable 0.30.0 or newer.

## A first example

Cut a hole through a box, remesh the result to quads, and lay out its UVs:

```sable
import Geometry
import Geometry.Remeshing
import Geometry.Uv
import Sable.Math.Geometry

let block = MeshShapes.create(ShapeParameters(kind: .Box, size: Vector3(4, 1, 4)))
let drill = MeshShapes.create(ShapeParameters(kind: .Cylinder, size: Vector3(1, 2, 1)))

// None if nothing is left of it.
let part = MeshBoolean.apply(block, drill, .Difference)!

let (quads, report) = Remesher.remesh(part, RemeshSettings(targetQuads: 400))
print("\(report.quadCount) quads, all quads: \(report.isAllQuad)")
for warning in report.warnings {
    print(warning)
}

// One coordinate for each face corner.
let (uvs, _, _) = try! UvUnwrap.all(quads, packing: PackSettings(resolution: 1024))
try! quads.setTexCoords(uvs)
```

## Where to start

| To | Call | In |
|---|---|---|
| make a box, sphere, cylinder, torus or stairs | `MeshShapes.create` | `Geometry` |
| edit a mesh | `EditMesh` and its extensions, `MeshOperations` | `Geometry` |
| join, cut out or intersect two meshes | `MeshBoolean.apply` | `Geometry` |
| cut a mesh by a plane | `MeshBoolean.planeCut` | `Geometry` |
| reduce a triangle mesh | `MeshSimplifier.simplify` | `Geometry` |
| check that a mesh is closed and manifold | `mesh.validate()` | `Geometry` |
| project a texture from a side, by each face, or wrapped around | `MeshSurfaces.project` | `Geometry` |
| unwrap and pack in one go | `UvUnwrap.all` | `Geometry.Uv` |
| do it a step at a time | `UvUnwrap.charts`, `flatten`, `pack` | `Geometry.Uv` |
| turn a mesh into quads | `Remesher.remesh` | `Geometry.Remeshing` |
| bake maps from one mesh onto another | `MapBaker.bake` | `Geometry.Baking` |
| get heights from a normal map | `NormalMapHeights.solve` | `Geometry.Baking` |
| carry UVs, colors and weights across | `AttributeTransfer.transfer` | `Geometry.Baking` |
| build cluster levels of detail | `MeshletBuilder.build` | `Geometry.Clusters` |
| bake a signed distance field | `MeshDistanceFieldBaker.bake` | `Geometry.DistanceFields` |
| work on heights and masks over the ground, whole or in tiles | `Field`, `FieldTiling` | `Geometry.Fields` |
| make noise and patterns, on the ground or in space | `Noise`, `FieldPattern` | `Geometry.Fields` |
| find ridges, valleys, sun, shelter and distances | `Field.forms`, `sunlight`, `distances` | `Geometry.Fields` |
| raise mountains that rivers cut into | `Uplift` | `Geometry.Terrain` |
| wear ground down with rain: gullies, fans and valley floors, at once or while you watch | `Erosion`, `ErosionRun` | `Geometry.Terrain` |
| cut cliffs back, lay beaches and bars, build deltas | `Coast` | `Geometry.Terrain` |
| blow sand into dunes, by its amount and the winds | `Dunes` | `Geometry.Terrain` |
| let it snow: drifts, hollows filled, faces bare | `Snow` | `Geometry.Terrain` |
| carve valleys with ice and leave moraines | `Glacier` | `Geometry.Terrain` |
| build volcanoes, run lava from one map into the next, blast craters | `Volcano`, `LavaFlow`, `Crater` | `Geometry.Terrain` |
| let loose ground slide, rock break up and slopes fail | `LooseGround`, `Landslide` | `Geometry.Terrain` |
| lay rock in beds with folds, faults and cracks | `RockLayers`, `RockCracks` | `Geometry.Terrain` |
| draw land: ridges, coasts, rivers from their mouths, stamps | `LandSketch`, `RiverGrowth`, `TerrainStamp` | `Geometry.Terrain` |
| make convex hulls, and split a solid into convex parts for physics | `ConvexHull`, `ConvexParts` | `Geometry` |
| build solids from shapes that melt together, and mesh them | `Solid`, `Volume` | `Geometry.Volumes` |
| sculpt a solid with brushes, meshing only what each one reaches | `Sculpture`, `SculptBrush` | `Geometry.Volumes` |
| let snow, mud and sand fall, pile up, be pressed and slide, and mesh what lies there | `GranularBody` | `Geometry.Granular` |
| simulate smoke, fire, explosions and dust, and store them frame by frame, as a loop where wanted | `SmokeScene`, `SmokeBody`, `SmokeRecording` | `Geometry.Smoke` |
| break a solid into pieces that fit, and find which touch | `Fracture` | `Geometry.Fracture` |
| break rock, concrete, glass, wood or sheet metal the way each does, with rough faces that still fit | `BreakSettings`, `BreakMaterial` | `Geometry.Fracture` |
| make cliffs with ledges and cracks, boulders, and scree to lay them on | `Cliffs`, `Rock`, `Scree` | `Geometry.Terrain` |
| join entrances and chambers by caves through soft rock, with dripstones, rubble and pools, and say where a person can walk | `CaveNetwork`, `CaveSettings` | `Geometry.Terrain` |
| make arches, sea stacks, hoodoos and slot canyons | `RockForms` | `Geometry.Terrain` |
| drive mines and road tunnels, and cut them, caves and rock forms into the ground without a gap | `Tunnel`, `GroundCut` | `Geometry.Terrain` |
| grow trees that make room for walls, rocks and each other | `TreeSkeleton`, `TreePreset` | `Geometry.Plants` |
| give a tree bark, twigs, wind data, hulls and levels of detail | `TreeMesh`, `TwigSettings` | `Geometry.Plants` |
| make grass, ferns, reeds, flowers, ivy, roots, stumps and logs | `Clump`, `Creeper`, `DeadWood` | `Geometry.Plants` |
| find warmth, rain, moisture, soil and biomes of a map, and where a plant does well | `Climate`, `BiomeMap`, `PlantNeeds` | `Geometry.Climate` |
| find the straight skeleton of a shape: roofs, strips along its sides, its middle line | `StraightSkeleton` | `Geometry.Planar` |
| join places by roads, trails, railways and power lines over land | `RouteNetwork`, `RouteLink` | `Geometry.Roads` |
| lay out a town: streets, blocks and the lots in them | `StreetPlan`, `LotPlan` | `Geometry.Roads` |
| make roads with lanes, curbs, markings and junctions | `RoadNetwork`, `RoadSurface` | `Geometry.Roads` |
| build bridges and tunnels, and fit the ground to a road | `RoadWorks`, `RoadGround` | `Geometry.Roads` |
| put a building on a lot: walls, stairs, roofs, levels of detail | `Building`, `BuildingMass`, `BuildingStyle` | `Geometry.Buildings` |
| lay out rooms and furnish them | `FloorPlan` | `Geometry.Buildings` |
| divide a length, a wall or a box by rules written as text | `Grammar` | `Geometry.Layout` |
| lay fences along a line, and bend meshes to it | `LineLayout`, `LinePath` | `Geometry.Layout` |
| hang cables and chains, run pipes, lay stone walls and stairs | `Cable`, `PipeRun`, `StoneWall`, `StairPath` | `Geometry.Layout` |
| fill a grid with tiles that fit, by their labels or as in an example, with a way through | `TileSet`, `TileGrid` | `Geometry.Layout` |
| pack bays in rows with aisles, and strew parts that do not overlap | `ShapePacking` | `Geometry.Layout` |
| join, cut and widen polygons, and lines into areas | `PlanarShape`, `PlanarArrangement` | `Geometry.Planar` |
| work on lines in the plane, and find the cheapest way | `Polyline`, `ShortestPaths` | `Geometry.Planar` |
| scatter points on ground, meshes, in space and along lines | `Scatter`, `PointSet` | `Geometry.Points` |
| cover the ground about a viewer with small things, made anew each time | `NearCover`, `CoverKind` | `Geometry.Points` |
| thin overlaps, find neighbors, stand points on the ground | `PointSet`, `PointNeighbors` | `Geometry.Points` |
| find where water runs, rivers and lakes, whole or in tiles | `Drainage`, `DrainageMap`, `RiverNetwork` | `Geometry.Terrain` |
| bake a navmesh, whole or in tiles | `NavMeshBaker.bake`, `bakeTiles` | `Geometry.Navigation` |

[`examples/mountain`](examples/mountain/src/main.sb) is a whole program: a mountain range
from a short file, by uplift, layered rock, rain and slides, with its pictures, masks,
rivers and mesh.

[`examples/showcase`](examples/showcase/src/main.sb) draws a picture of each row of this
table in 4K, and a page that shows them all:

```bash
cd examples/showcase
sable run --release -- target/showcase
```

Every public type has a doc comment, most with an example that the tests run. You
import only the modules you use: `Geometry.Clusters`, `Geometry.DistanceFields`,
`Geometry.Fields`, `Geometry.Navigation`, `Geometry.Uv` and `Geometry.Baking` need
only `Geometry`, and `Geometry.Remeshing` needs the last two as well.
`Geometry.Terrain` needs
`Geometry.Fields`. `Geometry.Testing` holds test meshes and comparisons, for tests of your own.

## On a graphics device

`packages/geometry-gpu` runs kernels of `Geometry.Fields`, `Geometry.Terrain`,
`Geometry.Points`, `Geometry.Granular`, `Geometry.Smoke`, `Geometry.Volumes`,
`Geometry.Baking` and `Geometry.DistanceFields` on Vulkan or Metal, on a device you give it. A `FieldRecipe` lists the
operations: noise, masks and blending, slope, bends, how much sky is seen, warping, blur,
resampling and distances. Those that follow each other are joined into one dispatch. The same
recipe runs on the CPU, which is what happens where there is no device or too little memory; the
result says which it was.

A device's result is within `recipe.tolerance(value)` of the CPU's, not the same bits.
Distances come from jump flooding: over 100 million samples, 265 were farther off than
rounding, by 0.26 of a sample at most.

Whether it is faster hangs on your hardware. On an Intel i9-13900 (24 cores) and the
graphics chip in it (UHD 770), with the fields' way there and back:

| | 1,024² CPU | device | 4,096² CPU | device | 8,192² CPU | device |
|---|---|---|---|---|---|---|
| noise, 8 octaves | 9 ms | 11 ms | 128 ms | 178 ms | 0.59 s | 0.67 s |
| slope | 1 ms | 5 ms | 10 ms | 82 ms | 0.11 s | 0.31 s |
| blur over 61 samples | 2 ms | 11 ms | 53 ms | 209 ms | 0.31 s | 0.78 s |
| sky seen within 100 samples | 202 ms | 191 ms | 1.5 s | 3.1 s | 4.3 s | 12.7 s |
| distances | 7 ms | 23 ms | 111 ms | 425 ms | 0.88 s | 1.8 s |
| rock and snow over warped hills, joined | 17 ms | 19 ms | 288 ms | 316 ms | 1.5 s | 1.2 s |

So on that machine the device is worth it for long recipes from 8,192² on, or to leave
the CPU free. Nobody has measured a graphics card yet: `sable bench GpuRecipeBench` in
`packages/geometry-gpu` does.

Erosion runs there too, to be watched: `GpuErosion` takes over an `ErosionRun`, records
as many steps into your frame as you ask for, and has the whole ground's height ready to
draw after any of them, coarse landforms first. It can be stopped, kept and gone on with,
on the device or the CPU. `GpuLooseGround` does the same for sand and rubble that slides.
On the same machine, from a changed setting to a height the CPU can read:

| | 1,025² CPU | device | 2,049² CPU | device |
|---|---|---|---|---|
| the first ten steps | 18 ms | 52 ms | 66 ms | 226 ms |
| landforms at a quarter of the detail | 0.30 s | 0.19 s | 0.64 s | 0.78 s |
| all of it | 2.1 s | 2.5 s | 8.0 s | 10.2 s |

The target for a 2,048² preview on that chip is a first picture within 0.25 s and a
quarter of the detail within 1 s, which it meets. `sable bench GpuErosionBench` measures
yours. The landforms are the CPU's, but not every sample is: over two maps of 1,025²,
worn 2 m deep on average, 99% of the samples were within 30 cm and the worst 2.7 m off,
and the total worn off agreed to 0.2%.

`GpuNearCover` makes the grass, stones and litter about a viewer in the frame they are drawn
in: a buffer of instances for each kind and the numbers of an indirect draw, that never pass
the CPU. A place has the same things whenever the viewer comes back, and none overlap. A cell
is as wide as the largest thing and costs that chip 10 ns, so 200,000 of them, 112 m each way
at half a meter, take 2 ms of a frame:

| cells about the viewer | 100² | 200² | 400² | 800² |
|---|---|---|---|---|
| CPU | 0.5 ms | 1.6 ms | 4.9 ms | 20 ms |
| device | 0.5 ms | 0.6 ms | 1.8 ms | 6.4 ms |

`GpuGranularBody` moves snow, wet soil and sand by the CPU's laws among the same obstacles, and
`run`, `settle` and `snow` take a device as well. No point is lost, momentum is kept to 0.1%, and
in the tests a heap rested within half a degree of the CPU's. A step of falling snow, of which a
second has 1,800 at a spacing of 4 cm:

| points | CPU | device |
|---|---|---|
| 200,000 | 7 ms | 14 ms |
| 2,000,000 | 131 ms | 137 ms |

`GpuSmokeBody` is a `SmokeBody` on the device, and `run` and `SmokeRecording.record` take one too.
Over a few steps it is within 0.2% of the CPU's; later two smokes that began alike drift apart, as
any do, so what every machine is to show is a recording. None of the smoke is lost, and as much flows
into each cell as out of it, to a limit you set. A thirtieth of a second of an explosion, half a
second after it began, and all of a recording of 100 frames:

| cells across | one frame, CPU | device | 100 frames, CPU | device | body at the end | recording |
|---|---|---|---|---|---|---|
| 128 | 0.60 s | 2.2 s | 1 min 34 s | 4 min 32 s | 0.3 GB | 0.6 GB |
| 256 | 3.7 s | 12 s | 11 min 42 s | stopped after 31 min | 1.8 GB | 3.3 GB |

`sable bench GpuSmokeBench` measures yours.

`GpuSculpture` is a `Sculpture` on the device, with the pieces of its mesh in buffers that can be
drawn as they are. One stroke with a ball on a rock 6 m across, at 3 cm, with all it changes meshed
again:

| ball's radius | 15 cm | 50 cm | 1.5 m |
|---|---|---|---|
| CPU | 4 ms | 11 ms | 15 ms |
| device | 9 ms | 16 ms | 47 ms |

The CPU is the faster one beside so small a graphics chip; on the device the mesh is where it is
drawn.

`MapBaker.bake` and `MeshDistanceFieldBaker.bake` take a device too. It casts the rays about each
texel, for occlusion, bent normals and thickness, and finds a distance field's samples. The maps are
the CPU's but for a texel here and there that is off by one ray. A sphere of 20,480 faces with 64
rays a texel, and fields of another of 16,000, with all transfers counted:

| | occlusion, 512² | occlusion, 1,024² | field, 32³ | field, 64³ |
|---|---|---|---|---|
| CPU | 125 ms | 457 ms | 16 ms | 140 ms |
| device | 318 ms | 1.07 s | 37 ms | 200 ms |

One ray for each texel, to where it lands on the source, stays on the CPU, which takes 39 ms for
all of them at 1,024². So do remeshing and unwrapping: of 0.3 s for 20,000 faces each, two thirds or
more go to work that follows the mesh from one face to the next, and what a device could do side by
side, the direction field and the flattening, is a sixth.

Rivers (`Drainage`) and mountain ranges (`Uplift`) stay on the CPU. They follow water
from each sample to the next in order; a device would go over the whole map once for each
sample of the longest river, 1,700 times on a 2,049² map the CPU does in 0.4 s.

## What you can rely on

- **The same result every time.** The same mesh and settings give the same bits on
  every run, at every thread count and on every system.
  `PortableMath` has the sine, exponential and others that make it so.
- **Broken input is handled.** Meshes with holes, NaNs, zero-area or duplicate faces
  and out-of-range indices do not crash or hang it. Each operation says what it
  does with them, and refuses with an error or a warning what it cannot use.
- **It uses your cores.** The heavy bakes and the remesher run in parallel, and the
  settings limit the threads where you need that. Unwrapping, the map, cluster and
  distance-field bakes and the transfer take a progress callback and a cancellation
  token; the remesher and the navmesh bake do not yet.

## Limits to know about

- The remesher can leave a few folded quads on very coarse targets and on patches
  one quad wide. `report.minScaledJacobian` is below zero when it did.
- A target far below what a shape's features need is not met: you get more quads
  than you asked for, and a warning.
- Booleans work best near the origin. A kilometer away from it, some results have
  an edge shared by more than two faces; `validate()` finds them.
- There is no lightmap bake, and no reading or writing of mesh files.

## Platforms

Linux, macOS and Windows, with the Sable version named in `sable-toolchain`.

## Contributing

[CONTRIBUTING.md](CONTRIBUTING.md) has the layout, the commands and how the tests
are run. Bugs and ideas go in the
[issues](https://github.com/SableLang/Geometry/issues).

## License

Apache-2.0.
