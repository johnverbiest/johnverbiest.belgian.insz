# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-01

The validation rules now follow the official Belgian sources
(see `docs/BelgiumRegistryRules.md`), and the API is stricter and more predictable.

### Breaking changes
- **Nothing throws for bad input any more.** `null`, a negative `long` and strings of 1-8 digits used to throw
  (`NullReferenceException` / `ArgumentOutOfRangeException`); they now return an invalid result
  (`InputIsNotANumber` / `InputIsWrongLength`).
- **Stricter input.** Only the digits `0-9` count: a sign (`"+0000356355"` used to be valid), non-ASCII digits and any other character are
  `InputIsNotANumber`; a negative `long` used to validate as its absolute value. Surrounding tabs and line breaks are now trimmed.
- **One error model.** A non-digit or a wrong length stops validation; for exactly 11 digits all errors are reported in the order
  checksum, date, sequence number (the date is only checked when the checksum is valid). The `InszNumber` in the result is present for
  every 11-digit input, flagged `IsValid = false` when a check fails.
- **`InszNumber` is an immutable class, not a record.** Use `new InszNumber(long)` (was `new InszNumber { Value = ... }`; it throws
  `ArgumentOutOfRangeException` for a negative or 12+ digit value). Equal numbers are now equal (`==`, `Equals`, hash code), `with`
  expressions are gone, and `ToFormattedString()` returns `null` for a number that is not valid.
- `InszValidationResult.ValidationErrors` is an `IReadOnlyList<ValidationError>` (was an array).
- `InszValidator.GetSex(string)` is no longer public.

### Changed (validation rules)
- Rijksregisternummer with month `00`: any day part `00`-`99` (incomplete date / counter overflow), exposing only the year.
- Rijksregisternummer with a known month and day `00` (`yyMM00`) is accepted, exposing only the year.
- BIS sequence numbers `000` and `999` are valid (still invalid for a Rijksregisternummer).
- BIS numbers created without basic identification data (month field `61`-`72`, Art. 5/1 of the Royal Decree of 22 June 2010) are
  accepted: no birth date, no birth year, sex not derivable (`Unknown`).
- BIS month field `20`/`40` accepts the incremented day part used when a series is exhausted (Art. 5).
- Rijksregisternummers `00 00 DD` with `DD` of `01` or more no longer report a birth year of 1900/2000.
- `docs/BelgiumRegistryRules.md` was rewritten, with a source and verification status for every rule.

## [0.1.0] - 2025-11-18

### Added
- Initial release of Belgian INSZ/NISS Number Validator
- Full validation support for INSZ/NISS numbers
- BIS number detection and validation
- Birth date extraction with century detection
- Sex determination from sequence numbers (where applicable)
- Support for multiple input formats (string, long, formatted)
- Static methods for simple usage scenarios
- Instance methods implementing IInszValidator for dependency injection
- Comprehensive XML documentation
- Support for .NET 8.0, .NET 6.0, and .NET Standard 2.0
- Thread-safe validation with lazy-loaded properties
- Detailed validation error reporting
- Zero external dependencies (except SourceLink for debugging)

### Features
- Validates checksum using modulo 97 algorithm
- Handles pre-2000 and post-2000 birth dates automatically
- Supports BIS numbers with unknown sex (+20) and known sex (+40)
- Automatic formatting character stripping (dots, dashes, spaces)
- Formatted output (YY.MM.DD-NNN.CC)

Releases 1.0.0 to 1.1.3 are listed on the [releases page](https://github.com/johnverbiest/johnverbiest.belgian.insz/releases).

[2.0.0]: https://github.com/johnverbiest/johnverbiest.belgian.insz/compare/v1.1.3...v2.0.0
[0.1.0]: https://github.com/johnverbiest/johnverbiest.belgian.insz/releases/tag/v0.1.0

