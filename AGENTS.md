# Working on Geometry: notes for coding agents

Geometry is the geometry of the Vixen port to Sable: meshes and mesh
operations, UV unwrapping and packing, remeshing and attribute transfer, and
the baking kernels — mesh maps, AO, the cluster-LOD build, the
distance-field bake and the navmesh bake — each taking meshes in and giving
arrays out.
It is ported from Vixen (`~/Projects/Vixen`: `Core/Vixen.Geometry`,
`Core/Vixen.Geometry.Uv`, `Core/Vixen.Geometry.Remeshing`, the bake of
`Core/Vixen.Rendering.DistanceFields` and of `Core/Vixen.Navigation`, the
cluster DAG of `Core/Vixen.Rendering.VirtualGeometry`, and the engine-free
part of `Editor/Vixen.Editor.Assets/MeshMaps`), and depends
on nothing but the Sable toolchain. [README.md](README.md) has the modules
and their tiers; [CONTRIBUTING.md](CONTRIBUTING.md) has the layout and the
commands; this file is what to hold to while changing things.

## Ground rules

- **Nothing but the toolchain.** No packages, no C, no bindings: no Eigen,
  no xatlas, no Recast, no MikkTSpace's C. Where something is missing, it is
  written here or in Sable's standard library — never pulled in.
- **No engine, no GPU, no editor, no assets.** Nothing here names an ECS, a
  renderer, a texture, an asset database or a window. A bake takes meshes and
  settings in and gives arrays out; encoding them as images, uploading them
  and showing them belong to vixen-engine and vixen-editor, and a dependency
  may point from those at this repository, never the other way.
- **The C# Vixen is the oracle.** Its tests are ported first, before the code
  they test is called done, and where a result is numerical the Sable answer
  is compared with what the C# gave on the same input (`tools/oracle`), to a
  tolerance the issue states. A difference is a bug here or in Vixen, and
  which it is is found out and written down, never averaged away. Vixen is
  retired once the port is done and is never changed: a bug found in it is
  fixed here (or ported as it is, by decision), and the difference from the
  frozen C# is written down beside the comparison.
- **Geometry primitives are Sable's.** Vectors, matrices, bounds, rays,
  `BoundingVolumeHierarchy`, `TriangleTree`, `ExactPredicates` and Delaunay
  are `Sable.Math.Geometry`'s; they are used, not copied. What they lack is
  added there (Rikarin/Sable#319, #320).
- **A gap in Sable is fixed in Sable.** Where the fix is too big for the
  change at hand, a workaround may stay only with an issue here that shows
  the gap, links the Sable issue, and names every place the workaround is
  used (file, line, what to undo), so it can be taken out when the gap
  closes. Label it `blocked: sable`.
- **Deterministic.** The same mesh and settings give the same result, bit for
  bit, on every run, debug or release, at every thread count: a parallel loop
  reduces in a fixed order, a sampler is seeded from its settings, and no
  hash-map order reaches a result.
- **Input is untrusted.** A mesh may be non-manifold, degenerate, have
  NaNs, zero-area faces, duplicate vertices or out-of-range indices: every
  operation says what it does with each, and none crashes or loops on them.
- **A layer that is not there is empty,** as in `EditMesh`: normals, colors,
  weights and per-face lists are an empty array or an empty `SkinBinding`,
  never `none`. Any other length than the mesh's is an error.
- **Vixen's workarounds are not ported.** Where the C# works around .NET or
  a library, the issue says so and the Sable is written without it.
- **Breaking changes are fine:** there are no users. No deprecation shims.
- **US spelling, in code and in text:** names, messages, comments, tests and
  documents (`color`, `center`, `neighbor`, `-ize`, `canceled`), as in Sable
  (Rikarin/Sable#5039). What is quoted keeps its own: Vixen's names and
  messages, and the keywords of the records in `tests/data`. The exceptions
  are listed in `tests/SpellingTests.sb`, which finds the rest.
- **One spelling for each thing.** Before adding API, look for what exists
  (here, and in Sable's library); extend it rather than add a rival.
- **One public type per file, named after it.** A private type that exists
  only to serve the public one in the same file may stay with it; the moment
  it is used elsewhere it gets its own file. A C# static class of many
  operations (`MeshOperations`) becomes extensions or free functions grouped
  by what they do, one file each.
- **Each module has an index file,** `src/<Module>/<Module>.sb` (`src/lib.sb`
  for `Geometry` itself), holding the module's own comment — what belongs in
  it, what it was ported from, what it is waiting on — and declaring nothing
  at all. Where the module has a type named like its last segment, the type
  keeps `<Type>.sb` and the index is `src/<Module>/<Segment>Module.sb`.
- **Every module is core or an extension,** listed in `package.sb`. A core
  module never imports an extension one, even through another (S3239); a new
  module gets a tier. `tests/PackageLayoutTests.sb` checks the listing,
  that an index file holds only its module, comments and imports, and that
  `tests:` names a reader for every folder of `tests/data`. That a file holds
  one public type, named after it, is not checked.

## Building and testing

```bash
sable check
sable test --affected origin/master --filter '!tag:nightly'
sable test --doc --affected origin/master
sable fmt --check
```

- Run from the repository root: tests find their data from there.
- **Run only the tests your change reaches, never the whole suite.**
  `sable test --affected origin/master` selects the test modules of the
  units your branch changed (commits, staged and unstaged edits, new files)
  and of every unit depending on them; `--list` says which and why. A pull
  request's CI runs the same selection; master's CI and the nightly run
  everything. While developing, a filter (`sable test <TestClass>`) is
  enough.
- A change to `package.sb` or `sable-toolchain` selects every
  test; that is the one case where the whole suite runs, and it does so
  through `--affected` too.
- Oracle data reaches its readers through `tests:` in `package.sb`, which
  names the `tests/data/` folders each test module reads. A test module that
  starts reading a folder adds it there. Any other changed file `--affected`
  lists as unmapped (a script, a bench) reaches no test: run the tests that
  use it by name.
- **One mode.** Everything runs in the default mode only, by decision
  (2026-12-06): `SABLE_GENERICS` is gone from Sable, and nothing runs with
  `SABLE_CHECK_SHARED=1`, in CI or by hand. An issue is done when its tests
  pass.
- **Two tiers.** Unit tests run on every pull request. A test that takes
  more than ten seconds in CI's debug build — a property run at its full count, a large mesh,
  an oracle comparison over a benchmark mesh — is tagged `nightly`
  (`@test(tags: ["nightly"])`) and runs in `.github/workflows/nightly.yml`.
  A property test is one test tagged `property`, at a tenth of its full
  count; the nightly tier runs it with `SABLE_TEST_CASES_SCALE=10`.
- The toolchain is pinned in `sable-toolchain`. Raising it is a change of its
  own, with the reason in the commit message.
- Before calling a change done, run the affected tests and doc examples,
  the affected nightly tests when the change reaches them
  (`SABLE_TEST_CASES_SCALE=10 sable test --release --affected origin/master
  --filter 'tag:nightly | tag:property'`), and every test whose expected
  values it changed.

## Tests

- `expect`, `require`, `expectThrows`, cases with `@test(arguments:)`,
  fixtures, `forAll`. One test file per type, named `<Type>Tests.sb` in
  `tests/`, its module `<Type>Tests`.
- **Vixen's tests are ported first,** named so they can be found beside the
  C# (`ArapTests.FlattensACylinderWithoutFolds` is `ArapTests`'s
  `flattensACylinderWithoutFolds`), with their tolerances as the C# had
  them. A tolerance loosened in the port says why in a comment.
- CsCheck's property tests become `forAll`, with the same generators, the
  same iteration count in the nightly tier and a tenth of it on a pull
  request.
- **No test may depend on the clock, the network or scheduling.** A time or
  memory target is a benchmark under `benches/`, never a test assertion.
- Test meshes are built in code. Data too large to commit is made by
  `tools/oracle/export.sh` under `tools/oracle/data`, and a test that needs
  it names it with `OracleFiles.need`, which skips until it is there and fails
  for a file that is committed.
- Each type has tests, doc comments with ```sable examples, and coverage of
  at least 85% of lines and 70% of branches.

## Porting from Vixen

- Read the C# before writing the Sable, and its tests: they say what the
  behavior is meant to be. Each issue names the files and lines it covers.
- Keep the names where they still fit, so a file can be read beside its
  original. Drop the `Vixen.` prefix: `Vixen.Geometry.Uv` is `Geometry.Uv`,
  `Vixen.Rendering.DistanceFields`' bake is `Geometry.DistanceFields`. An
  interface loses its `I`.
- Vixen's serialization and reflection attributes are not ported as
  attributes: a settings type is a plain `Sendable` struct with a public
  `validate()` that throws the module's error and is the one place its ranges
  are written; only the shapes', the remesher's and the transfer's are
  clamped where they are read instead, and their comments say to what. Settings
  and the results an engine loads derive `Serializable`, so that a stored build
  can be repeated; a type that holds a mesh or a closure does not
  (`BakeSettings`, `UvSettings`, `EditMesh`), and storing those is the
  engine's.
- Port bottom-up: `Geometry` first; then `Geometry.Uv` and `Geometry.Baking`; then
  `Geometry.Remeshing`, which imports both. `Geometry.Clusters`,
  `Geometry.DistanceFields` and `Geometry.Navigation` depend only on
  `Geometry` and can go beside them.

## Language habits

- `_ = expr` discards a value; `let _ = expr` is a lint warning.
- An `if let`/`while let` binding ends with the statement or the loop turn.
- A computed property is `var x: T => expr`, or `var x: T { get { ... } }`.
- `module` is a keyword: a variable cannot be named so.

## Commits and issues

- No `Co-Authored-By` lines in commit messages.
- `Fixes #N` only when every "Done when" item of the issue is truly met;
  otherwise `Part of #N`.
- A report or issue says what was not run or not verified, plainly.
