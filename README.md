# Geometry

Meshes and mesh operations, UV unwrapping and packing, remeshing and
attribute transfer, and the bake kernels — mesh maps, ambient occlusion, the
distance-field bake and the navmesh bake — written in
[Sable](https://github.com/Rikarin/Sable), each taking meshes in and giving
arrays out. It depends on nothing but the Sable toolchain.

It is being ported from the C# of [Vixen](https://github.com/Rikarin/Vixen):
`Vixen.Geometry`, `Vixen.Geometry.Uv` and `Vixen.Geometry.Remeshing` (about
42,000 lines, with 677 tests in 30,700 more), the bake of
`Vixen.Rendering.DistanceFields` and of `Vixen.Navigation`, the cluster DAG
of `Vixen.Rendering.VirtualGeometry`, and the engine-free part of the
editor's mesh maps. Nothing here names an engine, a
GPU, an asset or an editor: those are vixen-engine's and vixen-editor's, and
they depend on this repository, never the other way. Tracked upstream as
Sable [#357](https://github.com/Rikarin/Sable/issues/357), the first
repository of the port plan in
[#328](https://github.com/Rikarin/Sable/issues/328).

## Status

Bootstrapped: the modules exist, each with its index comment and nothing
else. [#1](https://github.com/SableLang/Geometry/issues/1) tracks the work
module by module, in the order it has to happen, and lists what is waiting
on Sable.

## The modules

The core is the library; an extension is built on it, and no core module
imports one (the compiler reports S3239 if one does).

| Module | Tier | What it is | Ported from |
|---|---|---|---|
| `Geometry` | core | `EditMesh`, topology and selection, parametric shapes, modelling verbs, booleans and plane cuts, surface attributes and collision shells, MikkTSpace, the simplifier | `Vixen.Geometry` (9.2k lines) |
| `Geometry.Uv` | core | charting, flattening (LSCM, ARAP), packing, texel density, stacking, UDIM tiles | `Vixen.Geometry.Uv` (8.0k; its sparse solvers go to Sable as `Sable.Math.Sparse`) |
| `Geometry.Baking` | core | the ray tree, the texel bake and its maps (normals, displacement, AO, bent normals, thickness, curvature, ids, edges, ...), attribute transfer | `Vixen.Geometry.Remeshing`'s `Transfer/` (8.0k), `MeshMapBake.Encode` |
| `Geometry.Remeshing` | core | conditioning, features, the cross field, the patch layout, quantisation, quad extraction, the remesher, symmetry and the layout atlas | `Vixen.Geometry.Remeshing` (15.6k) |
| `Geometry.Clusters` | core | the cluster-LOD build: partitioning, the cluster DAG, its validator and the CPU cut | `Vixen.Rendering.VirtualGeometry`, without its GPU page format (2.3k) |
| `Geometry.DistanceFields` | core | the mesh distance-field bake | `Vixen.Rendering.DistanceFields`' bake (0.5k) |
| `Geometry.Navigation` | core | the navmesh bake, after Recast, and the tile format the engine loads | `Vixen.Navigation/Baking` (5.2k) |
| `Geometry.Testing` | extension | test meshes, invariants, generators, comparisons with Vixen's output | new in this port |

Imports point one way: `Geometry`, then `Geometry.Uv`, `Geometry.Baking` and
`Geometry.Remeshing`; `Geometry.Clusters`, `Geometry.DistanceFields` and
`Geometry.Navigation` need only `Geometry`. Vectors, bounds, rays, the
bounding-volume hierarchy, the triangle tree, the exact predicates and
Delaunay triangulation are `Sable.Math.Geometry`'s.

## The C# Vixen as the oracle

Vixen's tests are ported before the code they test is called done, and where
a result is numerical the Sable answer is compared with what the C# made of
the same input, stage by stage, to the tolerance each issue states. Bit-for-bit
agreement with .NET is not the aim (the two maths libraries differ); within
Sable, every result is the same bits on every run, in every mode and at every
thread count.

## Building

The toolchain version is pinned in `sable-toolchain`.

```bash
sable check
```

```bash
sable test --filter '!tag:nightly'
```

```bash
sable test --doc
```

```bash
sable fmt --check
```

Tests run in two tiers: the unit tests on every pull request, and the tests
tagged `nightly` — property runs at their full counts, large meshes, and the
comparisons with Vixen — every night. A library module is run in three
modes, which CI does: the default, `SABLE_GENERICS=unspecialised`, and
`SABLE_CHECK_SHARED=1`.

## What is waiting on Sable

Some of the port cannot be finished until the standard library catches up:
a deterministic parallel loop over disjoint writes, sparse linear algebra
(`Sable.Math.Sparse`, which the unwrapper's flattening waits on), a
public closest point on a triangle, atomics on array elements, and a property
budget for the nightly tier. Each is an issue here, noting the workaround and
where it is used, so it can be taken out when the gap closes. See the
`blocked: sable` label.

## Licence

Apache-2.0.
