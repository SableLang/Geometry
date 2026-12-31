# What the tests read

Meshes and settings, and the results recorded for them. The records were made
once, by the program this package grew out of, and nothing writes them any
more: a test that no longer agrees with one is looked into, and where the new
answer is the better one the test says so and what it compares instead. What
this package records of itself is in `tests/__snapshots__` and in `bakes`,
which `sable test --bless` writes.

Every file is text, one record a line: a keyword and its values. Floats are
the shortest text that reads back as the same bits. A file ends with `end N`,
N the number of records before it, and a reader refuses one without it;
`mikk/known-values.txt` and the two `golden.txt` have none. The readers are in
`Geometry.Testing` (`RecordedMesh`, `RecordedField` and the others), where a
format is described, or in the one test that reads it. `package.sb` says which
tests read each folder.

| Files | What |
|---|---|
| `shapes`, `test-shapes`, `welds` | meshes built from parameters, their triangulation and report; triangle soups and what they weld to |
| `topology` | every walk over a mesh, from every seed |
| `operations`, `cleanup`, `surfaces` | the modeling verbs, the clean-up verbs, and normals, projections and smoothing, on small meshes |
| `boolean` | a thousand pairs of boxes united, subtracted and intersected, and plane cuts of every shape |
| `mikk`, `mikk-tangents` | tangent soups, the known tangents of mikktspace.c, and more |
| `simplifier`, `clusters`, `cluster-dag`, `cluster-cut` | simplified meshes; triangle graphs and their partitions; cluster DAGs and what the validator says of them; the cuts of them by error |
| `distance-fields` | meshes and their distance fields |
| `navigation` | levels and their height fields after each stage |
| `conditioning`, `remeshing`, `features`, `fields`, `layout`, `quantize`, `extract`, `atlas`, `remesh` | the remesher, stage by stage: each stage's record is the next one's input |
| `transfer` | attributes carried from one mesh to another |
| `uv`, `uv-charts`, `uv-all`, `packs` | flattened charts, charts, whole unwraps, and packed islands |
| `baking`, `encoding`, `occlusion`, `ids` | bake targets, 8-bit images of bakes, the occlusion's rays, and id colors |
| `ground` | real ground, as heights (`GroundShapes.smokyMountains`) |
| `bakes` | this package's own bakes (`BakeRecord`) |
| `remesh/golden.txt`, `clusters/golden.txt` | hashes of this package's own remeshes and cluster builds |
