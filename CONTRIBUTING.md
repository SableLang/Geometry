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
| `tests/meshes/` | the small test meshes, committed |
| `tests/data/` | what the C# Vixen made of the test inputs, written by `tools/oracle` (its `README.md` says from which commit) |
| `tools/meshes/` | the script that fetches the large test meshes |
| `tools/oracle/` | the C# exporter that writes `tests/data` (`export.sh --vixen PATH`), and, git-ignored, the data too large to commit |
| `benches/` | `@bench` programs and their targets, where `sable bench` finds them |
| `examples/` | programs built on the library |

A module's directory name is the part of its name after `Geometry.`, dots and
all: `Geometry.Uv` is `src/Uv/`, whose index file is `Uv.sb`.

**One public type per file, named after it**, and nothing else in it — see
[AGENTS.md](AGENTS.md). A file holds a type, or it holds a module's comment
and no declarations.

## The commands

```bash
sable check
```

```bash
sable test --filter '!tag:nightly'
```

```bash
sable test --filter 'tag:nightly'
```

```bash
sable test --doc
```

```bash
sable fmt
```

```bash
sable test --coverage
```

The three modes every module is run in:

```bash
sable test && SABLE_GENERICS=unspecialised sable test && SABLE_CHECK_SHARED=1 sable test
```

## The two tiers

The unit tests run on every pull request (`.github/workflows/ci.yml`). The
tests tagged `nightly` — property runs at their full counts, large meshes,
and the comparisons with the C# Vixen's output — run nightly
(`.github/workflows/nightly.yml`), and on a branch on request:

```bash
gh workflow run nightly.yml --ref <branch>
```

## Adding a module

1. Make `src/<Name>/` with an index file `src/<Name>/<Name>.sb` holding the
   module's comment and no declarations.
2. Give each type its own file beside it, named after the type.
3. Add the module to `modules:` in `package.sb` with its tier, `.core` or
   `.extension`. A core module may not import an extension one.
4. Add a `tests/<Type>Tests.sb` per type, and a row to the table in
   [README.md](README.md).

## Before opening a pull request

- `sable fmt --check`, `sable check`, `sable test` and `sable test --doc` all
  pass.
- The suite was run unfiltered, and in the three modes.
- Anything not run or not verified is said plainly in the description.
