# Contributing to Geometry

## The layout

| Where | What |
|---|---|
| `package.sb` | the manifest: the modules and their tiers |
| `sable-toolchain` | the toolchain version this repository is built with |
| `src/lib.sb` | the `Geometry` module's index: its comment, and no declarations |
| `src/<Type>.sb` | one file per type of `Geometry` itself |
| `src/<Module>/<Module>.sb` | that module's index: its comment, and no declarations |
| `src/<Module>/<Type>.sb` | one file per type, named after it |
| `tests/<Type>Tests.sb` | one per type, its module `<Type>Tests` |
| `tests/data/` | what the C# Vixen made of the test inputs, written by `tools/oracle` (its `README.md` says from which commit) |
| `tools/oracle/` | the C# exporter that writes `tests/data` (`export.sh --vixen PATH`), and, git-ignored, the data too large to commit |
| `benches/` | `@bench` programs and their targets, where `sable bench` finds them |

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
the property tests (tagged `property`) among them at a tenth of Vixen's
counts. The tests tagged `nightly` — large meshes and the comparisons with
the C# Vixen's output — and the property tests again, at one and a half times
Vixen's counts for a commit (`SABLE_TEST_CASES_SCALE=15`, which multiplies
every `forAll`'s cases), run nightly (`.github/workflows/nightly.yml`), and on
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

Many of the nightly tests skip, in CI too, and are meant to: what the C#
Vixen made of the benchmark meshes is too large to commit. With a checkout
of Vixen and .NET it is exported once, into `tools/oracle/data`, which git
ignores, and each test that reads it runs from then on:

```bash
tools/oracle/export.sh --vixen PATH
```

Where a file is missing, the test that reads it skips and names it.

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
   `.extension`. A core module may not import an extension one.
4. Add a `tests/<Type>Tests.sb` per type, and a row to the table in
   [README.md](README.md).

## Before opening a pull request

- `sable fmt --check` and `sable check` pass, and so does
  `sable test --doc --affected origin/master --filter '!tag:nightly'`.
- Anything not run or not verified is said plainly in the description.
