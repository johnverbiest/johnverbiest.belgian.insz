# AGENTS.md

> **Project goal:** the same Belgian INSZ / Rijksregisternummer / BIS validation as two packages:
> - a **.NET NuGet package** (`johnverbiest.belgian.insz`, `src/dotnet`)
> - an **npm package** (`johnverbiest.belgian.insz`, `src/typescript`)
>
> Both must follow the rules in **`docs/BelgiumRegistryRules.md`** (every rule there cites its official source) and pass the
> **shared test vectors** in `test-vectors/`.

## Repository layout

```
docs/BelgiumRegistryRules.md        Normative rules, with a source and verification status for every rule
docs/IT000_Rijksregisternummer.pdf  Local copy of the IBZ instruction (source S1 in the rules document)
test-vectors/*.json                 Shared test vectors: the contract between the two packages (see test-vectors/README.md)
src/dotnet/johnverbiest.belgian.insz/        Library, netstandard2.0, C# 12, nullable enabled, XML docs required (0 warnings)
src/dotnet/johnverbiest.belgian.insz.tests/  xUnit tests, net8.0 (see "Writing .NET tests")
src/typescript/                     npm package: TypeScript source in src/, jest tests in tests/
.github/workflows/build.yml         Build, test, pack, publish (GitVersion-driven versions)
```

## Commands

```bash
dotnet test src/dotnet/johnverbiest.belgian.insz.tests      # .NET: unit tests + all shared vectors
cd src/typescript && npm ci && npm test                      # TypeScript: jest + the same shared vectors
cd src/typescript && TZ=Pacific/Apia npm test                # dates must not depend on the local time zone
```

## How to change validation behaviour

1. Settle the rule in `docs/BelgiumRegistryRules.md` first, from an **official** source (IBZ/Rijksregister, KSZ/BCSS, Royal Decrees on
   ejustice). Where the sources are silent or disagree, say so in the document instead of guessing, and prefer the permissive choice
   (never reject a number that the authorities may have issued).
2. Add or change a vector in `test-vectors/*.json` that cites the rule, and watch it fail in **both** packages.
3. Change **both** implementations; they must give identical results (validity, the exact error list, birth date/year, BIS flag, sex).
4. Update the rules document's "Implementation status", the READMEs and the changelog.

The validation flow is part of the contract: normalise the input (strip space `-` `.` `/` `_`, trim surrounding ASCII whitespace); anything
but digits 0-9 is `InputIsNotANumber`; anything but 11 digits is `InputIsWrongLength`; for 11 digits collect all errors in the order checksum,
date, sequence number (the date is only checked when the checksum is valid). Validation never throws for bad input.

## Writing .NET tests (follow the `writing-csharp-unit-tests` skill)

- xUnit + AutoFixture + FakeItEasy + **AwesomeAssertions** (not FluentAssertions: v8+ is commercial).
- `[Theory, UnitTest]` gives every parameter from AutoFixture; pin edge cases with stacked `[UnitTest("value")]`; the SUT is the last parameter.
- Shared vectors are loaded with `[MemberDataUnitTest(nameof(Source))]`, where `Source` is a static member of the test class that returns
  `TestVectors.*`. **Do not use `MemberAutoDataAttribute`**: with AutoFixture.Xunit2 4.18.1 it silently runs only the first row.
  `MemberDataUnitTestAttribute` in `TestArchitecture/` is a replacement that runs every row.
- Name tests `Method_Condition_ExpectedBehavior`. Assert on results, not on calls.
- A test that never fails proves nothing: after adding a data-driven test, break one expectation on purpose and check that it fails.

## Versioning and commits

- Versions come from GitVersion (`GitVersion.yml`); put `+semver:major|minor|fix` in the merge commit message to bump.
- Every git commit must be signed.
- Never put a real person's INSZ/Rijksregister number in code, tests, docs, commit messages or search queries: use synthetic numbers.
