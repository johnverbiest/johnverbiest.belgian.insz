# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

`AGENTS.md` is the authoritative project guide (layout, workflow, test conventions). Read it first; the points below are what matters most.

## Commands

```bash
dotnet build src/dotnet -warnaserror                          # library must build with 0 warnings (XML docs required)
dotnet test src/dotnet/johnverbiest.belgian.insz.tests        # .NET tests + all shared vectors
dotnet test src/dotnet/johnverbiest.belgian.insz.tests --filter "FullyQualifiedName~InszValidatorInputTests"   # one class
cd src/typescript && npm ci && npm test                       # jest + the same shared vectors
cd src/typescript && npx jest -t "pattern"                    # one TS test
cd src/typescript && TZ=Pacific/Apia npm test                 # dates must not depend on the local time zone (CI also runs Etc/GMT+12)
cd src/typescript && npm run build                            # tsc
```

## Architecture

Two independent implementations of one specification, kept behaviourally identical:

- `src/dotnet/johnverbiest.belgian.insz` (netstandard2.0, C# 12): `InszValidator` (static `ValidateInsz` + instance `Validate` for DI via `IInszValidator`), immutable `InszNumber`, `InszValidationResult`, `ValidationError`.
- `src/typescript`: `src/validators/InszValidator.ts` (`static Validate` does not use `this`), `src/types/InszNumber.ts` (frozen).
- `docs/BelgiumRegistryRules.md` is the normative rules document; every rule cites an official source (S1–S13). Change it **before** the code.
- `test-vectors/*.json` is the contract between both packages; both test suites load the same files (format in `test-vectors/README.md`).

The validation flow is identical in both languages and is part of the contract: normalise (strip space `-` `.` `/` `_`, trim surrounding `\t\n\v\f\r`) → non-digits = `InputIsNotANumber` → not 11 digits = `InputIsWrongLength` (stop) → for 11 digits collect all errors in order checksum, date, sequence. The date is only evaluated when the checksum is valid (the century comes from the checksum). Validation never throws for bad input. `InszNumber` is present for every 11-digit input, with `IsValid=false` and null derived values on failure.

Changing a rule means: update the rules doc → add a vector and watch it fail in both packages → change both implementations → update READMEs/CHANGELOG.

## Gotchas

- **Never use `MemberAutoDataAttribute`**: with AutoFixture.Xunit2 4.18.1 it silently runs only the first row. Use `MemberDataUnitTestAttribute` (in `TestArchitecture/`). After adding a data-driven test, break one expectation on purpose to confirm it fails.
- .NET tests follow the `writing-csharp-unit-tests` skill (AwesomeAssertions, not FluentAssertions; `[Theory, UnitTest]`; SUT last; `Method_Condition_ExpectedBehavior`).
- Birth dates are midnight UTC in TypeScript; use `getUTC*` in tests.
- Never put a real INSZ/Rijksregister number in code, tests, docs, commits or search queries; use synthetic numbers.
- Versions come from GitVersion; add `+semver:major|minor|fix` to the merge commit message. Every commit must be signed.
