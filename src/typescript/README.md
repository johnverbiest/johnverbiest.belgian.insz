# Belgian INSZ/NISS Number Validator

[![npm version](https://badge.fury.io/js/johnverbiest.belgian.insz.svg)](https://www.npmjs.com/package/johnverbiest.belgian.insz)
[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](https://opensource.org/licenses/Apache-2.0)

A robust TypeScript library for validating, parsing, and working with Belgian national identification numbers (INSZ/NISS/RRN/BIS). Provides comprehensive validation, data extraction (birth date, sex, BIS detection), and supports multiple input formats.

## 📋 What is INSZ/NISS?

INSZ (Identificatienummer van de Sociale Zekerheid) or NISS (Numéro d'Identification de la Sécurité Sociale), also known as:
- **RRN** (Rijksregisternummer / Numéro de Registre National) - Regular national registry number
- **BIS** (Bis-nummer) - Temporary number for non-residents

These are unique 11-digit identification numbers assigned to individuals in Belgium.

## ✨ Features

- ✅ **Complete Validation** - Validates format, length, checksum, date, and sequence number
- 📅 **Birth Date Extraction** - Extracts birth date and year from valid numbers
- 👤 **Sex Detection** - Determines sex (Male/Female/Unknown) from sequence number
- 🔍 **BIS Detection** - Identifies temporary BIS numbers vs regular RRN
- 🎯 **Type-Safe** - Full TypeScript support with comprehensive type definitions
- 🔄 **Multiple Input Formats** - Accepts strings, numbers, or InszNumber objects
- 📝 **Detailed Error Messages** - Clear validation error reporting

## 📦 Installation

```bash
npm install johnverbiest.belgian.insz
```

```bash
yarn add johnverbiest.belgian.insz
```

```bash
pnpm add johnverbiest.belgian.insz
```

## 🚀 Quick Start

```typescript
import { InszValidator } from 'johnverbiest.belgian.insz';

const validator = new InszValidator();

// Validate a Belgian national number
const result = validator.Validate('85073003328');

if (result.isValid) {
  console.log('Valid INSZ number!');
  console.log('Birth Date:', result.inszNumber?.birthDate);
  console.log('Sex:', result.inszNumber?.sex);
  console.log('Is BIS:', result.inszNumber?.isBis);
} else {
  console.log('Invalid:', result.validationErrors);
}
```

## 📖 Usage Examples

### Basic Validation

```typescript
import { InszValidator } from 'johnverbiest.belgian.insz';

const validator = new InszValidator();

// Validate with string
const result1 = validator.Validate('85073003328');
console.log(result1.isValid); // true

// Validate with number
const result2 = validator.Validate(85073003328);
console.log(result2.isValid); // true

// Static method validation
const result3 = InszValidator.Validate('99010199789');
console.log(result3.isValid); // true
```

### Extracting Information

```typescript
import { InszValidator, Sex } from 'johnverbiest.belgian.insz';

const result = InszValidator.Validate('85073003328');

if (result.isValid && result.inszNumber) {
  const insz = result.inszNumber;
  
  // Access birth information
  console.log('Birth Date:', insz.birthDate?.toISOString().slice(0, 10)); // midnight UTC: use toISOString() or getUTC*()
  console.log('Birth Year:', insz.birthYear); // 1985
  
  // Check sex
  console.log('Sex:', insz.sex); // Sex.Male or Sex.Female or Sex.Unknown
  if (insz.sex === Sex.Male) {
    console.log('This is a male');
  }
  
  // Check if it's a BIS number
  console.log('Is BIS:', insz.isBis); // false (regular RRN)
  
  // Get formatted string
  console.log('Formatted:', insz.toFormattedString()); // "85.07.30-033.28"
  console.log('String:', insz.toString()); // "85073003328"
}
```

### Working with BIS Numbers

```typescript
import { InszValidator } from 'johnverbiest.belgian.insz';

// BIS numbers have month increased by 20 or 40
const result = InszValidator.Validate('85273003371'); // Month 27 = 07 + 20

if (result.isValid && result.inszNumber) {
  console.log('Is BIS:', result.inszNumber.isBis); // true
  console.log('Birth Date:', result.inszNumber.birthDate); // July 30, 1985
}
```

### Error Handling

```typescript
import { InszValidator, ValidationError } from 'johnverbiest.belgian.insz';

const result = InszValidator.Validate('12345678901');

if (!result.isValid) {
  console.log('Validation failed!');
  
  result.validationErrors.forEach(error => {
    switch (error) {
      case ValidationError.InputIsNotANumber:
        console.log('Input contains non-numeric characters');
        break;
      case ValidationError.InputIsWrongLength:
        console.log('Input must be exactly 11 digits');
        break;
      case ValidationError.ChecksumIsInvalid:
        console.log('Checksum validation failed');
        break;
      case ValidationError.DateIsInvalid:
        console.log('Birth date is invalid');
        break;
      case ValidationError.InvalidSequenceNumber:
        console.log('Sequence number is out of range');
        break;
    }
  });
}
```

### Working with InszNumber Objects

```typescript
import { InszNumber, InszValidator } from 'johnverbiest.belgian.insz';

// Create an InszNumber object
const insz = new InszNumber('85073003328');

// Validate it
const result = InszValidator.Validate(insz);

// Format the number
console.log(insz.toString()); // "85073003328"
console.log(insz.toFormattedString()); // "85.07.30-033.28"

// Access the numeric value
console.log(insz.value); // 85073003328
```

## 🔧 API Reference

### InszValidator

The main validator class for INSZ/NISS numbers.

#### Methods

##### `Validate(insz: string | number | InszNumber): InszValidationResult`

Validates an INSZ number and returns detailed validation results.

**Parameters:**
- `insz` - The INSZ number to validate (string, number, or InszNumber object)

**Returns:** `InszValidationResult` object containing:
- `isValid: boolean` - Whether the number is valid
- `inszNumber?: InszNumber` - The parsed number. Present for every input of exactly 11 digits (with `isValid: false` when a check fails); absent when the input is not a number or has the wrong length
- `validationErrors: ValidationError[]` - All errors found, in the order checksum, date, sequence number; empty when valid

`Validate` never throws: `null`, `undefined`, objects, negative or non-integer numbers are reported as `InputIsNotANumber`.

##### Static `Validate(insz: string | number | InszNumber): InszValidationResult`

Static version of the validate method. It does not depend on `this`, so it can be used as a callback: `numbers.map(InszValidator.Validate)`.

### InszNumber

Represents a Belgian INSZ number with extracted information. Instances are immutable (frozen). `new InszNumber(value)` creates an unvalidated number and throws a `RangeError` for anything but an integer of at most 11 digits.

#### Properties

- `value: number` - The numeric value of the INSZ
- `hasBeenValidated: boolean` - Whether this number has been validated
- `isValid: boolean | null` - Validation result
- `isBis: boolean | null` - Whether this is a BIS number
- `birthDate: Date | null` - Extracted birth date, as midnight UTC of that day (use `getUTC*()` or `toISOString()`)
- `birthYear: number | null` - Extracted birth year
- `sex: Sex | null` - Extracted sex

#### Methods

- `toString(): string` - Returns the 11-digit string representation
- `toFormattedString(): string | null` - Returns the formatted string (XX.XX.XX-XXX.XX), or `null` when the number is not valid

### Sex Enum

```typescript
enum Sex {
  Unknown = 'Unknown',
  Female = 'Female',
  Male = 'Male'
}
```

### ValidationError Enum

```typescript
enum ValidationError {
  InputIsNotANumber = 'InputIsNotANumber',
  ChecksumIsInvalid = 'ChecksumIsInvalid',
  InputIsWrongLength = 'InputIsWrongLength',
  DateIsInvalid = 'DateIsInvalid',
  InvalidSequenceNumber = 'InvalidSequenceNumber'
}
```

## ⚠️ Breaking changes in 2.0.0 (migrating from 1.x)

- **`Validate` never throws and no longer depends on `this`.** `null`, `undefined`, objects, negative or non-integer numbers
  are `InputIsNotANumber`. You can pass `InszValidator.Validate` as a callback (`list.map(InszValidator.Validate)`) or destructure it.
- **`birthDate` is midnight UTC** of the birth date (it used to be local midnight, which showed the previous day in `toISOString()`
  in Belgium). Use `getUTCFullYear()` / `getUTCMonth()` / `getUTCDate()` or `toISOString().slice(0, 10)`.
- **One error model, same as the .NET package.** A non-digit or a wrong length stops validation. For exactly 11 digits *all* errors are
  reported, in the order checksum → date → sequence number (the date is only checked when the checksum is valid). `inszNumber` is
  present for every 11-digit input, with `isValid: false` when a check fails; it used to be missing after a checksum error and
  to claim `isValid: true` after a date error.
- **Surrounding tabs and line breaks are trimmed** (like in .NET); other non-digit characters are `InputIsNotANumber`.
- **`InszNumber` is immutable** (frozen, `readonly` fields). `new InszNumber(value)` throws a `RangeError` for anything but an integer of
  at most 11 digits, and `toFormattedString()` is `null` unless the number is valid.
- `IInszValidator` and `InszValidationResult` are exported as types (`export type`).
- **Rule corrections** (see [docs/BelgiumRegistryRules.md](https://github.com/johnverbiest/johnverbiest.belgian.insz/blob/master/docs/BelgiumRegistryRules.md)): month `00` accepts any day part `00`–`99`; a known month with day `00`
  is accepted; BIS sequence numbers `000` and `999` are valid; BIS month field `61`–`72` (creation date, no birth date or year) is
  accepted; month field `20`/`40` accepts incremented day parts.

## 🎯 INSZ Number Format

An INSZ number consists of 11 digits with the following structure:

```
YY MM DD SSS CC
│  │  │  │   └─ Check digits (2 digits)
│  │  │  └───── Sequence number (3 digits)
│  │  └──────── Day of birth (2 digits)
│  └─────────── Month of birth or month placeholder (2 digits)
└────────────── Year of birth (2 digits)
```

### Month Encoding

- **00-12**: Regular RRN (month `00` = unknown month, see the IT000 incomplete-date rules in [docs/BelgiumRegistryRules.md](https://github.com/johnverbiest/johnverbiest.belgian.insz/blob/master/docs/BelgiumRegistryRules.md)). The sex is always derived from the sequence number (odd = male, even = female)
- **20-32**: BIS number with sex unknown at issuance (real month + 20; `20` = month unknown)
- **40-52**: BIS number with sex known at issuance (real month + 40; `40` = month unknown). The sex is derived from the sequence number (odd = male, even = female)
- **61-72**: BIS number created when no basic identification data is known (real month + 60). The date part is the *creation date* of the number, not a birth date: no birth date and no birth year are exposed, and the sex cannot be derived (reported as `Unknown`)

### Sequence Number

- **Odd numbers (001, 003, 005, ...)**: Male
- **Even numbers (002, 004, 006, ...)**: Female
- **Range**: RRN 001-998 (000 and 999 are never assigned); BIS 000-999 (all values are valid; parity gives the sex only when the sex is known at issuance)

### Checksum

The last 2 digits are calculated using modulo 97:
- For dates before 2000: `97 - (first 9 digits % 97)`
- For dates after 2000: `97 - ((2 + first 9 digits) % 97)`

**Century limitation:** the checksum can only tell the 2000s from earlier dates. The 1800s and 1900s share the same checksum series (official IT000 document), so every number passing the pre-2000 checksum is reported as 19xx; a person born in the 1800s gets a birth year 100 years too late.

## 📚 Additional Resources

- [Official Belgian Government Documentation](https://www.ibz.rrn.fgov.be/)
- [INSZ Format Specification](https://www.ksz-bcss.fgov.be/nl/insz)

## 🤝 Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## 📄 License

This project is licensed under the Apache License 2.0 - see the [LICENSE](https://github.com/johnverbiest/johnverbiest.belgian.insz/blob/master/LICENSE) file for details.

## 👨‍💻 Author

**John Verbiest**

## 🐛 Issues

Found a bug or have a feature request? Please open an issue on [GitHub](https://github.com/johnverbiest/johnverbiest.belgian.insz/issues).

## 🔗 Related Packages

- [.NET Version](https://www.nuget.org/packages/johnverbiest.belgian.insz/) - NuGet package for .NET applications

---

Made with ❤️ in Belgium

