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

Meshes and settings go in and arrays come out. The package knows of no GPU, no renderer
and no file format, so it fits in a build tool, an editor or a game alike. A second one,
[`geometry-gpu`](#on-a-graphics-device), runs some of it on a graphics device.

## Install

```bash
sable add geometry --git https://github.com/SableLang/Geometry
```

There is no tagged release yet, so this takes the tip of `master`; your lock file
pins the commit. The API may still change between commits.

It needs Sable 0.28.0 or newer.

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
let (uvs, _) = try! UvUnwrap.all(quads, packing: PackSettings(resolution: 1024))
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
| unwrap and pack in one go | `UvUnwrap.all` | `Geometry.Uv` |
| do it a step at a time | `UvUnwrap.charts`, `flatten`, `pack` | `Geometry.Uv` |
| turn a mesh into quads | `Remesher.remesh` | `Geometry.Remeshing` |
| bake maps from one mesh onto another | `MapBaker.bake` | `Geometry.Baking` |
| carry UVs, colors and weights across | `AttributeTransfer.transfer` | `Geometry.Baking` |
| build cluster levels of detail | `MeshletBuilder.build` | `Geometry.Clusters` |
| bake a signed distance field | `MeshDistanceFieldBaker.bake` | `Geometry.DistanceFields` |
| work on heights and masks over the ground, whole or in tiles | `Field`, `FieldTiling` | `Geometry.Fields` |
| make noise and patterns, on the ground or in space | `Noise`, `FieldPattern` | `Geometry.Fields` |
| find ridges, valleys, sun, shelter and distances | `Field.forms`, `sunlight`, `distances` | `Geometry.Fields` |
| raise mountains that rivers cut into | `Uplift` | `Geometry.Terrain` |
| wear ground down with rain: gullies, fans and valley floors | `Erosion` | `Geometry.Terrain` |
| let loose ground slide, rock break up and slopes fail | `LooseGround`, `Landslide` | `Geometry.Terrain` |
| lay rock in beds with folds, faults and cracks | `RockLayers`, `RockCracks` | `Geometry.Terrain` |
| draw land: ridges, coasts, rivers from their mouths, stamps | `LandSketch`, `RiverGrowth`, `TerrainStamp` | `Geometry.Terrain` |
| make convex hulls, and split a solid into convex parts for physics | `ConvexHull`, `ConvexParts` | `Geometry` |
| build solids from shapes that melt together, and mesh them | `Solid`, `Volume` | `Geometry.Volumes` |
| break a solid into pieces that fit, and find which touch | `Fracture` | `Geometry.Fracture` |
| make cliffs with ledges and cracks, boulders, and scree to lay them on | `Cliffs`, `Rock`, `Scree` | `Geometry.Terrain` |
| grow trees that make room for walls, rocks and each other | `TreeSkeleton`, `TreePreset` | `Geometry.Plants` |
| give a tree bark, twigs, wind data, hulls and levels of detail | `TreeMesh`, `TwigSettings` | `Geometry.Plants` |
| make grass, ferns, reeds, flowers, ivy, roots, stumps and logs | `Clump`, `Creeper`, `DeadWood` | `Geometry.Plants` |
| find warmth, rain, moisture, soil and biomes of a map, and where a plant does well | `Climate`, `BiomeMap`, `PlantNeeds` | `Geometry.Climate` |
| find the straight skeleton of a shape: roofs, strips along its sides, its middle line | `StraightSkeleton` | `Geometry.Planar` |
| join places by roads, trails, railways and power lines over land | `RouteNetwork`, `RouteLink` | `Geometry.Roads` |
| lay out a town's streets and blocks, and edit them one by one | `StreetPlan` | `Geometry.Roads` |
| divide a block into lots, and find where on them to build | `LotPlan`, `Lot` | `Geometry.Roads` |
| make roads into meshes with junctions, lanes and markings | `RoadNetwork`, `RoadSurface` | `Geometry.Roads` |
| build their bridges, tunnels and walls, and shape the ground for them | `RoadWorks`, `RoadGround` | `Geometry.Roads` |
| divide a length, a wall or a box into parts by rules written as text: fences, facades, shelves | `Grammar`, `LayoutBox` | `Geometry.Layout` |
| put fences, hedges and lamps along a line on the ground, with posts at corners | `LineLayout`, `LinePart` | `Geometry.Layout` |
| bend a mesh along a line, or make a rail of a section | `LinePath` | `Geometry.Layout` |
| hang cables, ropes and chains, and lay pipes and ducts | `Cable`, `PipeRun` | `Geometry.Layout` |
| build walls of fitted stones, and stairs on slopes | `StoneWall`, `StairPath` | `Geometry.Layout` |
| make a building of a lot, or of a rough mesh: walls, windows, doors toward the street, stairs, roofs, and a mesh for each level of detail | `Building`, `BuildingMass`, `BuildingStyle` | `Geometry.Buildings` |
| put a gable, hip, mansard, shed or flat roof on any plan, with dormers, chimneys and gutters | `BuildingRoof` | `Geometry.Buildings` |
| divide a floor into rooms, flats and corridors with doors, stairs one can walk, and furniture that leaves the ways free | `FloorPlan`, `InteriorSettings`, `FurnitureRule` | `Geometry.Buildings` |
| join, cut and widen polygons, and lines into areas | `PlanarShape`, `PlanarArrangement` | `Geometry.Planar` |
| work on lines in the plane, and find the cheapest way | `Polyline`, `ShortestPaths` | `Geometry.Planar` |
| scatter points on ground, meshes, in space and along lines | `Scatter`, `PointSet` | `Geometry.Points` |
| thin overlaps, find neighbors, stand points on the ground | `PointSet`, `PointNeighbors` | `Geometry.Points` |
| find where water runs, rivers and lakes, whole or in tiles | `Drainage`, `DrainageMap`, `RiverNetwork` | `Geometry.Terrain` |
| bake a navmesh, whole or in tiles | `NavMeshBaker.bake`, `bakeTiles` | `Geometry.Navigation` |

[`examples/mountain`](examples/mountain/src/main.sb) is a whole program: a mountain range
from a short file, by uplift, layered rock, rain and slides, with its pictures, masks,
rivers and mesh.

Every public type has a doc comment, most with an example that the tests run. You
import only the modules you use: `Geometry.Clusters`, `Geometry.DistanceFields`,
`Geometry.Fields`, `Geometry.Navigation`, `Geometry.Uv` and `Geometry.Baking` need
only `Geometry`, and `Geometry.Remeshing` needs the last two as well.
`Geometry.Terrain` needs
`Geometry.Fields`. `Geometry.Testing` holds test meshes and comparisons, for tests of your own.

## On a graphics device

The package `geometry-gpu` makes some of the same results on a device of
[Platform](https://github.com/SableLang/Platform)'s, which you open and own. So far that
is one kernel: the blur of a field. Ask for the result, and the CPU makes it wherever the
device cannot:

```sable
let kernels = try GpuKernels(device)
let soft = heights.blurred(radius: 20, on: kernels)
if let why = soft.fellBack {
    print("made on the CPU: \(why.description())")
}
```

`GpuBlur` records the same work into a frame of your own, in slices, and `GpuField` and
`GpuPoints` hold fields and points in buffers your shaders can read.

- **Close, not equal.** A device agrees with the CPU within a tolerance that each kernel
  states (`GpuBlur.tolerance`). Where machines must agree to the bit, use the CPU.
- **Faster on a real graphics card, perhaps not on a small one.** The CPU's versions use
  every core. Measure yours with `sable bench` in `packages/geometry-gpu`.
- **Vulkan and Metal.** With WebGPU in a browser the CPU makes everything: the kernels are
  not compiled for it, and a page cannot wait for a buffer to be read back.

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
