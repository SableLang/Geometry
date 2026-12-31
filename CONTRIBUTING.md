# Contributing to Geometry

## The layout

| Where | What |
|---|---|
| `workspace.sb` | the workspace: every directory of `packages/` |
| `examples/` | programs that use the package as any other does, each a package of its own outside the workspace |
| `sable-toolchain` | the toolchain version this repository is built with |
| `packages/geometry/` | the package everything here is about; it depends on nothing |
| `packages/geometry-gpu/` | the kernels that run on a graphics device; it depends on `geometry` and on Platform |

In a package:

| Where | What |
|---|---|
| `package.sb` | the manifest: the modules and their tiers |
| `src/lib.sb` | the root module's index: its comment, and no declarations |
| `src/<Type>.sb` | one file per type of the root module |
| `src/<Module>/<Module>.sb` | that module's index: its comment, and no declarations |
| `src/<Module>/<Type>.sb` | one file per type, named after it |
| `tests/<Type>Tests.sb` | one per type, its module `<Type>Tests` |
| `tests/data/` | recorded inputs and results the tests read (its `README.md` says what is in it) |
| `benches/` | `@bench` programs and their targets, where `sable bench` finds them |

`sable check` and `sable fmt` work on every package from the root. **Tests and
benchmarks are run from their package's directory,** `packages/geometry` or
`packages/geometry-gpu`: they find their files from there.

A generator has no recorded result to be compared with, so its tests check what must be
true: `GeneratorChecks` has the seeds, threads, tiles, limits and bits, and
`GroundChecks`, `GroundMeasures`, `ValleyMeasures` and `Invariants` what is made. `GroundShapes` is ground
whose answers are known, and some that is real. `GroundChecksTests.aGeneratorWithItsChecks`
is one with all its checks, to copy. A `GroundPicture` in `tests/data/pictures` is for a
person to judge: record it with `SABLE_UPDATE_SNAPSHOTS=1 sable test NAME`, look at it, and
say in the commit what it shows. Each generator has a benchmark under `benches/`, which
the nightly compares with the day before.

## The showcase

`examples/showcase` draws what the library makes. A new feature gets a row in README's
table and a picture here: an `Entry` in one of the `src/*Scenes.sb`, with the types it
shows, and a function that makes its `Scene`. The program says which types of the table no
picture shows. While working on one, draw it small:

```bash
cd examples/showcase
sable run --release -- target/quick --quick --only=coast,trees
sable run --release -- target/showcase
```

The second makes all of them in 4K, and `index.html` beside them: a reference with the
types of each picture, what their comments say and their examples, and a list of all public
types. It takes hours and up to 40 GB of memory, as the films are simulated in up to 512
cells along a side; what they simulated is kept in `target/frames`, to be deleted when a
simulation changes. `--only` draws a few again and leaves the others as they are. The folder
can be put on any web server as it is. The nightly draws those of single parts small
(`--quick --parts`), so that none stops working.

## The kernels

A kernel is a Raven file in `packages/geometry-gpu/shaders`. What it compiles to, for
Vulkan and for Metal, is checked in beside it, so a user of the package needs no compiler.
After changing one, from `packages/geometry-gpu`:

```bash
tools/compile-shaders.sh
```

Metal's form needs SPIRV-Cross's C library (`libspirv-cross-c-shared0` on Ubuntu, or
`brew install spirv-cross`). CI compiles Vulkan's again and fails where it differs; Metal's
depends on the library's version, so it is not compared: compile both.

Every kernel has a test that runs it and the CPU's version on the same input and compares
them, on each of `Backend.all`: with `KernelCheck.expectAgrees` where the result is a
`Field`, `GeneratorChecks.expectAgrees` where it is an array of numbers, and by measures of its own where it is a body, points, maps or a mesh. The tests skip a backend your system has
not. On Linux without a graphics card, `mesa-vulkan-drivers` has a software device, and
`vulkan-validationlayers` makes a wrong use of Vulkan fail the test:

```bash
cd packages/geometry-gpu && PLATFORM_REQUIRE_VULKAN=1 sable test --doc
```

A module's directory name is the part of its name after `Geometry.`, dots and
all: `Geometry.Uv` is `src/Uv/`, whose index file is `Uv.sb`.

**One public type per file, named after it**, and nothing else in it — see
[AGENTS.md](AGENTS.md). A file holds a type, or it holds a module's comment
and no declarations.

US spelling, in code and in text: `tests/SpellingTests.sb` finds a British
word, and lists the quoted ones that stay.

## The commands

```bash
sable check
```

```bash
sable test --doc --affected origin/master --filter '!tag:nightly'
```

```bash
SABLE_TEST_CASES_SCALE=10 sable test --release --affected origin/master --filter 'tag:nightly | tag:property'
```

`--doc` runs the examples in the doc comments beside the unit tests, not
instead of them. `--affected origin/master` runs only the tests a change since master can
reach (`--list` says which and why), the readers of any `tests/data/`
folder changed among them (`tests:` in `package.sb`). A pull request's CI
runs the same; master's CI and the nightly run every test.

```bash
sable fmt
```

```bash
sable test --coverage
```

## The two tiers

The unit tests run on every pull request (`.github/workflows/ci.yml`),
the property tests (tagged `property`) among them at a tenth of their full
count. The tests tagged `nightly`, which are the large meshes, and the property
tests again, at one and a half times their full count
(`SABLE_TEST_CASES_SCALE=15`, which multiplies every `forAll`'s cases), run
nightly (`.github/workflows/nightly.yml`), and on
a branch on request:

```bash
gh workflow run nightly.yml --ref <branch>
```

The nightly's cases are others every night (`SABLE_TEST_SEED=random`). The
first line of the run and the failure both name the seed and the scale, and the
same two make the same cases again, on any machine:

```bash
sable test --release <TestClass>.<test> --seed <seed> --cases-scale 15
```

What a night finds becomes a test of its own, with the input the failure prints.

## The benchmarks

A change that is meant to be faster, or might be slower, is measured against the
code it started from. Both are built and run in turn on your machine:

```bash
sable bench MapBakerBench --compare origin/master
```

The nightly run compares every benchmark with the day before in the same way, and
fails where one is more than 15 % slower. The machine has to be quiet for the numbers
to mean anything. A time or a memory target belongs in `benches/`, never in a test. The
inputs are built in code (`Geometry.Testing`'s `BenchMeshes`).

## Adding a module

1. Make `src/<Name>/` with an index file `src/<Name>/<Name>.sb` holding the
   module's comment and no declarations.
2. Give each type its own file beside it, named after the type.
3. Add the module to `modules:` in `package.sb` with its tier, `.core` or
   `.extension`, and what it may import to the table in
   `tests/PackageLayoutTests.sb`. A core module may not import an extension one.
4. Add a `tests/<Type>Tests.sb` per type, and a row to the table in
   [README.md](README.md).

## Before opening a pull request

- `sable fmt --check` and `sable check` pass, and so does
  `sable test --doc --affected origin/master --filter '!tag:nightly'`.
- Anything not run or not verified is said plainly in the description.
