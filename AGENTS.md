# Working on Geometry: notes for coding agents

Geometry is meshes and mesh operations, UV unwrapping and packing, remeshing,
baking (mesh maps, AO, cluster LODs, distance fields, navmeshes), and the algorithms
that make a world: fields, terrain, fracture, plants, roads and buildings (#416). Each
takes arrays, meshes and settings in and gives arrays and meshes out. It is a workspace
of two packages: `geometry`, which depends on nothing but the Sable toolchain, and
`geometry-gpu` (#451), which runs some of the same kernels on a graphics device.
[README.md](README.md) is for its users; [CONTRIBUTING.md](CONTRIBUTING.md) has the
layout and the commands; this file is what to hold to while changing things. Paths below
are in `packages/geometry` unless they say otherwise.

## Ground rules

- **Nothing but the toolchain.** No packages, no C, no bindings: no Eigen,
  no xatlas, no Recast, no MikkTSpace's C. Where something is missing, it is
  written here or in Sable's standard library — never pulled in.
- **No engine, no editor, no assets.** Nothing here names an ECS, a renderer, an
  asset database, a window, or a graph of generators. A generator takes settings and
  arrays in and gives arrays out; encoding them as images, placing them in a world
  and showing them belong to the engine or the editor that uses it, and a
  dependency may point from those at this repository, never the other way.
- **The GPU is `geometry-gpu`'s.** `geometry` never names a graphics device, and is
  whole without the other package: whatever has a kernel has the CPU's version first.
  `geometry-gpu` depends on `geometry` and Platform, and its shaders are Raven files
  of its own, compiled before use: Engine depends on this repository, so nothing of
  Engine's can be used here, and what both need is written small in each.
- **Which module may import which** is the table in `tests/PackageLayoutTests.sb`.
- **A result changes only by decision.** Numerical results are held to
  recorded ones (`tests/data`, `tests/__snapshots__`), to a tolerance the test
  states. A difference is a bug until it is shown to be an improvement: which
  it is is found out and written down beside the test, never loosened away,
  and a snapshot is blessed again only with the reason in the commit message.
- **New algorithms are checked by what must be true,** as nothing says what their
  result should be: what is conserved, invariants, cases with a known answer, and
  reference pictures for a person to judge. `Geometry.Testing` has the checks (#456).
- **Fast.** Hot loops use SIMD and allocate nothing they need not. A change to
  one is timed with `sable bench` before and after; the nightly compares every
  benchmark with the day before.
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
  On every system too: the sine, exponential and the like are `PortableMath`'s,
  never `Sable.Math`'s, which are the system's (`PackageLayoutTests` looks).
- **Input is untrusted.** A mesh may be non-manifold, degenerate, have
  NaNs, zero-area faces, duplicate vertices or out-of-range indices: every
  operation says what it does with each, and none crashes or loops on them.
- **A layer that is not there is empty,** as in `EditMesh`: normals, colors,
  weights and per-face lists are an empty array or an empty `SkinBinding`,
  never `none`. Any other length than the mesh's is an error.
- **Breaking changes are fine:** there are no users. No deprecation shims.
- **US spelling, in code and in text:** names, messages, comments, tests and
  documents (`color`, `center`, `neighbor`, `-ize`, `canceled`), as in Sable
  (Rikarin/Sable#5039). What is quoted keeps its own: the keywords and
  messages of the records in `tests/data`. The exceptions
  are listed in `tests/SpellingTests.sb`, which finds the rest.
- **A new feature is shown.** It gets a row in README's table and a picture in
  `examples/showcase` ([CONTRIBUTING.md](CONTRIBUTING.md) says how).
- **One spelling for each thing.** Before adding API, look for what exists
  (here, and in Sable's library); extend it rather than add a rival.
- **One public type per file, named after it.** A private type that exists
  only to serve the public one in the same file may stay with it; the moment
  it is used elsewhere it gets its own file. Many operations of
  one kind (`MeshOperations`) are extensions or free functions grouped by what
  they do, one file each.
- **Each module has an index file,** `src/<Module>/<Module>.sb` (`src/lib.sb`
  for `Geometry` itself), holding the module's own comment — what belongs in
  it, what it is waiting on — and declaring nothing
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
sable fmt --check
sable check
cd packages/geometry
sable test --doc --affected origin/master --filter '!tag:nightly'
```

- Run the tests from `packages/geometry`: they find their data from there. The other
  two cover every package from the root.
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
- Recorded data reaches its readers through `tests:` in `package.sb`, which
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
  a comparison over a benchmark mesh — is tagged `nightly`
  (`@test(tags: ["nightly"])`) and runs in `.github/workflows/nightly.yml`.
  A property test is one test tagged `property`, at a tenth of its full
  count; the nightly tier runs it with `SABLE_TEST_CASES_SCALE=15` and
  another seed each night.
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
- A tolerance that is loosened says why in a comment.
- A property test runs a tenth of its full count on a pull request, and all of
  it in the nightly tier.
- **No test may depend on the clock, the network or scheduling.** A time or
  memory target is a benchmark under `benches/`, never a test assertion.
- Test meshes are built in code, or are small records under `tests/data`.
- Each type has tests, doc comments with ```sable examples, and coverage of
  at least 85% of lines and 70% of branches.

## Generators

What makes a part of a world keeps these (#418). `GeneratorChecks` has a check of one
line for each, and a generator's tests call them all.

- **A seed.** Every generator with a random choice takes a `Seed`. A value is worked
  out from the seed and the place it is for, never drawn from a stream, so a tile gives
  alone what it gives beside others. Two uses of one seed each take a `branch`.
- **The CPU is the reference,** the same bits on every system, at every thread count,
  whole or by tiles. The elementary functions are `PortableMath`'s, and a sum over
  threads is added up in a fixed order.
- **A device agrees within a tolerance** that its kernel states, not to the bit. So what
  machines share, or send each other, is made on the CPU or stored.
- **Units** are meters, degrees in settings, and years where a process has a time. A
  setting never counts samples: a result at half the spacing is the same land with more
  detail, to what the generator's comment states.
- **Large results** take `GeneratorLimits` (threads and memory), a `progress:` and a
  `cancel:` as the bakes do, say what memory they need before they start, and throw
  their module's `TooLarge` and `Canceled`.

## Settings and results

- A settings type is a plain `Sendable` struct with a public `validate()` that
  throws the module's error and is the one place its ranges are written; only
  the shapes', the remesher's and the transfer's are clamped where they are
  read instead, and their comments say to what.
- Settings, the results an engine loads and the reports of how they were made
  derive `Serializable`, so that a stored build can be repeated; a type that holds a mesh or a closure does not
  (`BakeSettings`, `UvSettings`, `EditMesh`), and storing those is the
  engine's.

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
