# Contributing to Funcky

Contributions are more than welcome. This guide collects what a change needs before it can be merged; most of it is
checked by the build, the rest by review. If you want something easy to start with, look at the issues marked
[good first issue].

## Before you start

* **Bug fixes and small additions:** open a pull request right away. A short issue first is welcome but not required.
* **New features and anything breaking:** open an issue first, or comment on the existing one. Issues labelled
  [to discuss] have open design questions; the decision is recorded in the issue before the implementation starts.
* Breaking changes only ship in a major version (see [Versioning](#versioning-and-compatibility)), so they wait for
  the milestone of the next major.

## Building and testing

You need the .NET 11 SDK (`global.json` pins the feature band) and the .NET 10, 9 and 8 runtimes, because the test
projects run on every supported framework. On Windows, `Funcky.Test` and `Funcky.Xunit.Test` also run on .NET Framework 4.8.

```sh
dotnet build -p:TreatWarningsAsErrors=true
dotnet test
```

* **Build with warnings as errors.** CI does, and a warning that passes locally (a missing public API entry, a
  StyleCop rule) fails the pull request.
* **The tests run on [Microsoft.Testing.Platform]**, configured in `global.json`. `dotnet test --project Funcky.Test`
  runs one project; arguments after `--` go to the test platform, for example
  `dotnet test --project Funcky.Test -- --filter-query "/*/*/OptionTest/*"`. Visual Studio's Test Explorer works as usual.
* In Git Bash, write MSBuild properties as `-p:Name=Value`; `/p:` is rewritten to a path.
* `dotnet pack` fails locally on purpose: packages are only published from CI.

## Code

* **Style** comes from [Polyadic.CodeStyle] (StyleCop and the .NET analyzers) and is enforced by the build. The
  ordering rules are strict: public members before private ones, no method after a nested type, usings sorted.
* **Funcky analyzes itself.** The built-in rules (λ0xxx) and the opt-in rules of Funcky.Analyzers (λ1xxx) run on
  the whole repository. For example, λ0001 forbids `Option.TryGetValue` outside of iterators and catch filters,
  also in library code, and the test analyzers want `Assert.Some(expected, option)` instead of
  `Assert.Equal(expected, Assert.Some(option))`. Follow the diagnostic; suppress a rule only in the file that
  implements or tests the very thing the rule replaces, with a comment saying why.
* **Mark pure members `[Pure]`**, so discarded results are reported, and constrain the type parameters of the
  monads `notnull`.
* **New extension members use C# 14 extension blocks**, unless the lowered static method would get a different
  generic signature than the classic extension method it replaces.
* **Dependencies:** the core `Funcky` package takes no new dependencies (see the dependency policy in the
  [README](README.md#dependency-policy)). Interoperability with another library goes into its own package.

### Public API

Every package tracks its public API with [PublicApiAnalyzers], per target framework, in
`<Project>/PublicAPI/<framework>/PublicAPI.Unshipped.txt`. A new public member needs a line in the `Unshipped` file
of every framework that compiles it; the build reports `RS0016` until it has one. The code fix of `RS0016` in the IDE
writes the line for the current framework. From the command line, run once per framework:

```sh
TargetFramework=net11.0 dotnet format analyzers Funcky/Funcky.csproj --diagnostics RS0016 --severity info --include-generated
```

Extension blocks get two lines each: the block member and the lowered static method. Never edit the `Shipped`
files; they are updated when a release is prepared.

### New analyzer rules

A rule needs the next free ID of its series (see the [rule overview]), an entry in `AnalyzerReleases.Unshipped.md`
of its project, tests in `Funcky.Analyzers.Test`, and a documentation page `Documentation/src/analyzer-rules/λNNNN.md`
that the rule's help link points to. Because the repository runs its own analyzers, a new warning may fire in
Funcky itself: build the whole solution with `dotnet build Funcky.slnx --no-incremental -warnaserror`, since an
incremental build skips the analysis of unchanged projects.

## Tests

* Every change comes with tests; a bug fix with a test that fails without the fix.
* The tests use xUnit.net v3 and the assertions of Funcky.Xunit.v3 (`Assert.Some`, `Assert.Ok`, `Assert.Left` and
  so on). Properties that should hold for any input are [FsCheck] properties.
* Async operators exist on several frameworks: they are tested in `Funcky.Test` on .NET 10 and newer and in
  `Funcky.Async.Test` on older frameworks, so a change to one usually needs the same test in the other.
* A test that enumerates a possibly endless sequence needs a limit, or a bug fills the memory instead of failing.

## Documentation

The documentation is an [mdBook] in `Documentation/src`, published at <https://polyadic.github.io/funcky/>.

```sh
mdbook serve Documentation
```

* **Document every user-facing change** in the chapter of the type or operation it changes, and verify each API name
  against the source.
* **Mark new API with the version that introduces it.** The 4.x book is built from `main`, so it shows features
  before they are released. Put `*Since Funcky 4.1.0.*` under the heading of a new section, write "(`ToResult` since
  Funcky 4.1.0)" for a new member mentioned in running text, and give a table that mixes old and new members a
  "Since" column.
* **Style:** explain the idea first, then the members, ordered from the one to prefer to the last resort. Link the
  analyzer rule that flags the worse alternative.
* **Marble diagrams** are `.swirly` files rendered by `yarn build-marble-graphics` in `Documentation/`.
* Spelling is checked by [typos] in CI; project-specific words go into `typos.toml`.

## Changelog

Every user-facing change adds a bullet to `changelog.md`, under an `## Unreleased: …` heading at the top that names the
packages and versions to be released, for example `## Unreleased: Funcky 4.1.0`. Create that heading if it is missing,
or extend it with your package.

* Start the bullet with what kind of change it is: `New:`, `Fix:`, `Breaking:`, `Deprecated:`, `Performance:` or
  `Documentation:`. Name the package when it is not Funcky, as in `Fix (Funcky.Xunit.v3 2.0.1):`.
* Write for the user of the package: what changes for them and what they have to do. A breaking change says how
  to migrate.
* Changes to the repository itself (tests, CI, refactorings) need no bullet.

## Versioning and compatibility

* Funcky follows [Semantic Versioning]. Every package has its own version (`VersionPrefix` in its project file).
* **Breaking changes**, including removed target frameworks and a higher Roslyn baseline for the analyzers, only
  ship in a major version; [SupportPolicy.md](SupportPolicy.md) lists which frameworks and SDKs are supported.
* Minor versions only add. Instead of removing a member in a minor version, mark it `[Obsolete]` with a message that
  names the replacement, and remove it in the next major.

## Pull requests

* Branch from `main` and open the pull request against `main`. `main` and the `release/*` branches are protected:
  every change goes through a pull request with an approving review, and a maintainer merges it.
* Link the issue (`Closes #123`) and set the milestone of the release the change belongs to.
* Describe what changed, why, and how you verified it. Mention what you could not check.
* CI builds and tests on Linux and Windows, checks spelling, runs the xUnit.net v3 compatibility matrix and the
  trimming and AOT tests.

## Releases

Releases are made by the maintainers:

1. A release pull request turns the `Unreleased` heading of the changelog into the release heading, moves every
   `PublicAPI.Unshipped.txt` into its `Shipped` file, moves new analyzer rules from `AnalyzerReleases.Unshipped.md`
   to the `Shipped` file, and raises the `VersionPrefix` of every package that changed.
2. After the merge, the merge commit on `main` gets a tag: the plain Funcky version (`4.1.0`), or the package
   and its version for a release of a single package (`Funcky.Xunit.v3-2.0.1`).
3. The tag starts the publish workflow, which packs every package and pushes it to NuGet with trusted publishing.
   Packages whose version is already on NuGet are skipped.
4. A maintainer creates the GitHub release from the tag.

## License

Unless you explicitly state otherwise, any contribution intentionally submitted for inclusion in the work by you, as
defined in the Apache-2.0 license, shall be dual licensed under the MIT and the Apache-2.0 license, without any
additional terms or conditions.

[good first issue]: https://github.com/polyadic/funcky/labels/good%20first%20issue
[to discuss]: https://github.com/polyadic/funcky/labels/to%20discuss
[Microsoft.Testing.Platform]: https://learn.microsoft.com/dotnet/core/testing/microsoft-testing-platform-intro
[Polyadic.CodeStyle]: https://www.nuget.org/packages/Polyadic.CodeStyle
[PublicApiAnalyzers]: https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/PublicApiAnalyzers/PublicApiAnalyzers.Help.md
[rule overview]: https://polyadic.github.io/funcky/book/analyzer-rules.html
[FsCheck]: https://fscheck.github.io/FsCheck/
[mdBook]: https://github.com/rust-lang/mdBook
[typos]: https://github.com/crate-ci/typos
[Semantic Versioning]: https://semver.org/spec/v2.0.0.html
