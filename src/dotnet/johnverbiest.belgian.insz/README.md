# Belgian INSZ/NISS Number Validator

[![NuGet](https://img.shields.io/nuget/v/johnverbiest.belgian.insz.svg)](https://www.nuget.org/packages/johnverbiest.belgian.insz/)
[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](https://opensource.org/licenses/Apache-2.0)

A .NET library for validating and parsing Belgian national identification numbers: the INSZ / NISS, which is the Rijksregisternummer (RN) for people in the National Register and the BIS number for everyone else. The rules follow the official Belgian sources; every rule and its source is documented in [BelgiumRegistryRules.md](https://github.com/johnverbiest/johnverbiest.belgian.insz/blob/master/docs/BelgiumRegistryRules.md).

- Validates length, check digits, date and sequence number, and reports **all** problems at once.
- Extracts birth date, birth year, sex and whether the number is a BIS number.
- Accepts a string (formatted or not), a `long` or an `InszNumber`.
- Never throws for bad input. Immutable, thread-safe results. No dependencies. Targets .NET Standard 2.0.
- The same behaviour as the [npm package](https://www.npmjs.com/package/johnverbiest.belgian.insz), checked against shared test vectors.

## Installation

```bash
dotnet add package johnverbiest.belgian.insz
```

## Quick start

```csharp
using johnverbiest.belgian.insz;

var result = InszValidator.ValidateInsz("85.07.30-033.28");

if (result.IsValid)
{
    var insz = result.InszNumber!;
    Console.WriteLine(insz.BirthDate);          // 1985-07-30 (DateTime, Kind = Unspecified)
    Console.WriteLine(insz.BirthYear);          // 1985
    Console.WriteLine(insz.Sex);                // Male
    Console.WriteLine(insz.IsBis);              // false
    Console.WriteLine(insz.ToFormattedString()); // 85.07.30-033.28
}
else
{
    Console.WriteLine(string.Join(", ", result.ValidationErrors));
}
```

### Input

```csharp
InszValidator.ValidateInsz("85.07.30-033.28");   // string; space - . / _ are ignored anywhere
InszValidator.ValidateInsz("85073003328");
InszValidator.ValidateInsz(85073003328L);        // long, padded with leading zeros to 11 digits
InszValidator.ValidateInsz(new InszNumber(85073003328L));
```

Only the digits `0-9` count. Surrounding tabs and line breaks are trimmed. Signs, letters, non-ASCII digits, `null` and a negative `long` give `InputIsNotANumber`.

### Dependency injection

```csharp
services.AddSingleton<IInszValidator, InszValidator>();

public class UserService(IInszValidator validator)
{
    public bool IsValid(string? insz) => validator.Validate(insz).IsValid;
}
```

The static `ValidateInsz` methods and the instance `Validate` methods behave identically.

### BIS numbers

```csharp
var result = InszValidator.ValidateInsz("85273003371");  // month field 27 = July + 20
result.InszNumber!.IsBis;     // true
result.InszNumber.BirthDate;  // 1985-07-30
```

## Validation flow

1. The input is normalised (formatting characters removed, surrounding whitespace trimmed).
2. Anything but the digits `0-9` gives `InputIsNotANumber`; anything but 11 digits gives `InputIsWrongLength`. Validation stops here.
3. For 11 digits, **all** errors are collected, in this order: `ChecksumIsInvalid`, `DateIsInvalid`, `InvalidSequenceNumber`. The date is only checked when the check digits are valid, because the century comes from the check digits.

`InszValidationResult.InszNumber` is present for every 11-digit input; it has `IsValid == false` and no derived values when a check failed.

## API

### `InszValidator` / `IInszValidator`

| Method | Description |
|--------|-------------|
| `static ValidateInsz(string?)` | Validates a string. |
| `static ValidateInsz(long)` | Validates a number. |
| `static ValidateInsz(InszNumber?)` | Validates an `InszNumber` by its value. |
| `Validate(string?)`, `Validate(long)`, `Validate(InszNumber?)` | Same, as instance methods. |

### `InszValidationResult`

| Property | Type | Description |
|----------|------|-------------|
| `IsValid` | `bool` | Whether the number is valid. |
| `InszNumber` | `InszNumber?` | The parsed number. `null` when the input is not a number or has the wrong length. |
| `ValidationErrors` | `IReadOnlyList<ValidationError>` | Every error found, in the order above; empty when valid. |

### `InszNumber`

Immutable, with value equality (`==`, `Equals`, `GetHashCode`). `new InszNumber(long)` creates an unvalidated number and throws `ArgumentOutOfRangeException` for a negative value or more than 11 digits.

| Member | Type | Description |
|--------|------|-------------|
| `Value` | `long` | The number. |
| `HasBeenValidated` | `bool` | Whether it went through the validator. |
| `IsValid` | `bool?` | `null` when not validated. |
| `IsBis` | `bool?` | `null` unless valid. |
| `BirthDate` | `DateTime?` | Only when the full date is known (see below). |
| `BirthYear` | `int?` | Only when the year is known. |
| `Sex` | `Sex?` | `null` unless valid; `Sex.Unknown` when it cannot be derived. |
| `ToString()` | `string` | The 11 digits, for example `85073003328`. |
| `ToFormattedString()` | `string?` | `85.07.30-033.28`, or `null` when the number is not valid. |

### Enums

```csharp
public enum Sex { Unknown, Female, Male }

public enum ValidationError
{
    InputIsNotANumber, ChecksumIsInvalid, InputIsWrongLength, DateIsInvalid, InvalidSequenceNumber
}
```

## Number format

```
YY MM DD SSS CC
│  │  │  │   └─ check digits
│  │  │  └───── sequence number
│  │  └──────── day
│  └─────────── month (encodes the number type)
└────────────── year (two digits)
```

| Month field | Meaning | Birth date / year | Sex |
|-------------|---------|-------------------|-----|
| `00`-`12` | Rijksregisternummer. `00` = unknown month (the day part is then a counter, `00`-`99`). A known month with day `00` is accepted. | Date if complete, else year only (none for `YY 00` with a non-zero day) | Parity of the sequence number |
| `20`-`32` | BIS, sex unknown at issuance (month + 20; `20` = month unknown) | As above | `Unknown` |
| `40`-`52` | BIS, sex known at issuance (month + 40; `40` = month unknown) | As above | Parity of the sequence number |
| `61`-`72` | BIS created without basic identification data (month + 60). The date is the *creation date* of the number. | None | `Unknown` |

- **Sequence number:** Rijksregisternummer `001`-`998` (`000` and `999` are invalid); BIS `000`-`999`. Odd is male, even is female, where the sex is derivable.
- **Check digits:** `97 - (first 9 digits mod 97)`; for people born from 2000 the digit `2` is prefixed, so `97 - ((2000000000 + first 9 digits) mod 97)`. Numbers passing the first check are reported as 19xx, because 18xx and 19xx cannot be told apart.

The sources (Royal Decrees, IBZ and KSZ documents), the verification status and the open points are in [BelgiumRegistryRules.md](https://github.com/johnverbiest/johnverbiest.belgian.insz/blob/master/docs/BelgiumRegistryRules.md).

## Breaking changes in 2.0.0 (migrating from 1.x)

- **Nothing throws for bad input any more.** `null`, a negative `long` and strings of 1-8 digits used to throw (`NullReferenceException` / `ArgumentOutOfRangeException`); they now return an invalid result (`InputIsNotANumber` / `InputIsWrongLength`).
- **Stricter input.** A sign (`"+0000356355"` used to be valid), non-ASCII digits and any other character are `InputIsNotANumber`; a negative `long` used to validate as its absolute value. Surrounding tabs and line breaks are now trimmed.
- **One error model.** For exactly 11 digits all errors are reported (checksum, date, sequence number); the `InszNumber` in the result is present for every 11-digit input.
- **`InszNumber` is an immutable class, not a record.** Use `new InszNumber(85073003328L)` (was `new InszNumber { Value = ... }`). Equal numbers are now equal, `with` expressions are gone, and `ToFormattedString()` is `null` for a number that is not valid.
- `InszValidationResult.ValidationErrors` is an `IReadOnlyList<ValidationError>` (was an array).
- `InszValidator.GetSex(string)` is no longer public.
- **Rule corrections:** month `00` accepts any day part `00`-`99`; a known month with day `00` is accepted; BIS sequence numbers `000` and `999` are valid; BIS month field `61`-`72` is accepted (no birth date or year); month field `20`/`40` accepts incremented day parts. Numbers accepted before may now report a different birth date or year, or none.

See the [changelog](https://github.com/johnverbiest/johnverbiest.belgian.insz/blob/master/src/dotnet/johnverbiest.belgian.insz/CHANGELOG.md).

## Links

- [GitHub repository](https://github.com/johnverbiest/johnverbiest.belgian.insz) and [issues](https://github.com/johnverbiest/johnverbiest.belgian.insz/issues)
- [npm package](https://www.npmjs.com/package/johnverbiest.belgian.insz) (TypeScript / JavaScript)
- [Rules and sources](https://github.com/johnverbiest/johnverbiest.belgian.insz/blob/master/docs/BelgiumRegistryRules.md)
- Licensed under the [Apache License 2.0](https://github.com/johnverbiest/johnverbiest.belgian.insz/blob/master/LICENSE). Author: John Verbiest.
