using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace johnverbiest.belgian.insz;

/// <summary>
/// Validates Belgian INSZ / NISS numbers (Rijksregisternummer and BIS).
/// The rules and their official sources are documented in docs/BelgiumRegistryRules.md.
/// </summary>
/// <remarks>
/// <para>
/// The validation flow is the same for every overload and never throws for bad input. The input is normalised (a string
/// loses spaces, <c>-</c>, <c>.</c>, <c>/</c>, <c>_</c> and surrounding whitespace); anything but the digits 0-9 is
/// <see cref="ValidationError.InputIsNotANumber"/>; anything but 11 digits is <see cref="ValidationError.InputIsWrongLength"/>.
/// For 11 digits all errors are collected, in the order checksum, date, sequence number. The date is only evaluated when the
/// check digits are valid, because the century comes from the checksum.
/// </para>
/// <para>
/// Use the static <c>ValidateInsz</c> methods for simple scenarios, or the instance <c>Validate</c> methods when you need
/// <see cref="IInszValidator"/> for dependency injection.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var result = InszValidator.ValidateInsz("85.07.30-033.28");
/// if (result.IsValid)
/// {
///     Console.WriteLine($"Birth year: {result.InszNumber!.BirthYear}");
/// }
/// else
/// {
///     foreach (var error in result.ValidationErrors)
///     {
///         Console.WriteLine($"Error: {error}");
///     }
/// }
/// </code>
/// </example>
public class InszValidator : IInszValidator
{
    private enum ChecksumMode
    {
        Before2000,
        After2000
    }

    private enum MonthKind
    {
        /// <summary>Rijksregisternummer: month 00-12 (00 = unknown month).</summary>
        Rn,
        /// <summary>BIS, sex unknown at issuance: month field 20-32 (20 = unknown month).</summary>
        BisSexUnknown,
        /// <summary>BIS, sex known at issuance: month field 40-52 (40 = unknown month).</summary>
        BisSexKnown,
        /// <summary>BIS created without basic identification data (KB 22 June 2010, Art. 5/1): month field 61-72, date = creation date.</summary>
        BisCreationDate,
        /// <summary>Not a defined encoding.</summary>
        Invalid
    }

    /// <summary>
    /// Validates a Belgian INSZ number provided as an integer.
    /// </summary>
    /// <param name="inszNumber">The number; it is padded with leading zeros to 11 digits. A negative value is <see cref="ValidationError.InputIsNotANumber"/>.</param>
    /// <returns>The validation result.</returns>
    public static InszValidationResult ValidateInsz(long inszNumber) =>
        inszNumber < 0
            ? NotANumber()
            : ValidateInsz(inszNumber.ToString("D11", CultureInfo.InvariantCulture));

    /// <summary>
    /// Validates a Belgian INSZ number provided as an <see cref="InszNumber"/>, by its value.
    /// </summary>
    /// <param name="inszNumber">The number; <c>null</c> is <see cref="ValidationError.InputIsNotANumber"/>.</param>
    /// <returns>The validation result.</returns>
    public static InszValidationResult ValidateInsz(InszNumber? inszNumber) =>
        inszNumber is null ? NotANumber() : ValidateInsz(inszNumber.Value);

    /// <summary>
    /// Validates a Belgian INSZ number provided as a string.
    /// </summary>
    /// <param name="inszString">
    /// The number. Spaces, <c>-</c>, <c>.</c>, <c>/</c> and <c>_</c> are ignored anywhere (so "85.07.30-033.28" and "85073003328"
    /// are the same number), and surrounding whitespace (tab, line feed, carriage return) is trimmed. Every other character
    /// must be one of the digits 0-9: signs, letters and non-ASCII digits are <see cref="ValidationError.InputIsNotANumber"/>.
    /// <c>null</c> is also <see cref="ValidationError.InputIsNotANumber"/>.
    /// </param>
    /// <returns>The validation result.</returns>
    public static InszValidationResult ValidateInsz(string? inszString)
    {
        if (inszString is null)
        {
            return NotANumber();
        }

        var insz = Normalize(inszString);

        if (!IsAllAsciiDigits(insz))
        {
            return NotANumber();
        }

        if (insz.Length != 11)
        {
            return InszValidationResult.Invalid(null, ValidationError.InputIsWrongLength);
        }

        var value = long.Parse(insz, NumberStyles.None, CultureInfo.InvariantCulture);
        var errors = new List<ValidationError>();

        var mode = GetChecksumMode(insz);
        if (mode is null)
        {
            errors.Add(ValidationError.ChecksumIsInvalid);
        }

        var monthKind = GetMonthKind(ParseDigits(insz, 2, 2));

        (DateTime? birthDate, int? birthYear)? dateData = null;
        if (mode is not null)
        {
            dateData = InterpretDate(insz, monthKind, mode.Value);
            if (dateData is null)
            {
                errors.Add(ValidationError.DateIsInvalid);
            }
        }

        var sequenceNumber = ParseDigits(insz, 6, 3);
        var isBis = monthKind is MonthKind.BisSexUnknown or MonthKind.BisSexKnown or MonthKind.BisCreationDate;
        // RN: 001-998 (IT000). BIS: 000-999 are all valid (KSZ "Registries: concepten en regels" par. 4.1).
        if (!isBis && (sequenceNumber == 0 || sequenceNumber == 999))
        {
            errors.Add(ValidationError.InvalidSequenceNumber);
        }

        if (errors.Count > 0 || dateData is null)
        {
            return InszValidationResult.Invalid(InszNumber.CreateInvalid(value), errors.ToArray());
        }

        return InszValidationResult.Valid(InszNumber.CreateValid(
            value, isBis, dateData.Value.birthDate, dateData.Value.birthYear, GetSex(monthKind, sequenceNumber)));
    }

    /// <inheritdoc/>
    public InszValidationResult Validate(long inszNumber) => ValidateInsz(inszNumber);

    /// <inheritdoc/>
    public InszValidationResult Validate(InszNumber? inszNumber) => ValidateInsz(inszNumber);

    /// <inheritdoc/>
    public InszValidationResult Validate(string? inszString) => ValidateInsz(inszString);

    private static InszValidationResult NotANumber() =>
        InszValidationResult.Invalid(null, ValidationError.InputIsNotANumber);

    /// <summary>
    /// The sex. RN: parity of the sequence number. BIS: parity only when the sex was known at issuance; for BIS numbers
    /// with an unknown sex and for creation-date numbers (Art. 5/1 says nothing about sex) it cannot be derived.
    /// </summary>
    private static Sex GetSex(MonthKind monthKind, int sequenceNumber)
    {
        if (monthKind is MonthKind.BisSexUnknown or MonthKind.BisCreationDate)
        {
            return Sex.Unknown;
        }

        return sequenceNumber % 2 == 0 ? Sex.Female : Sex.Male;
    }

    private static MonthKind GetMonthKind(int monthField)
    {
        if (monthField <= 12) return MonthKind.Rn;
        if (monthField >= 20 && monthField <= 32) return MonthKind.BisSexUnknown;
        if (monthField >= 40 && monthField <= 52) return MonthKind.BisSexKnown;
        if (monthField >= 61 && monthField <= 72) return MonthKind.BisCreationDate;
        return MonthKind.Invalid;
    }

    private static bool IsValidCalendarDate(int year, int month, int day) =>
        month >= 1 && month <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month);

    private static DateTime CalendarDate(int year, int month, int day) => new DateTime(year, month, day);

    /// <summary>
    /// Interprets the YYMMDD part. Returns null when it is not a valid encoding.
    /// See docs/BelgiumRegistryRules.md sections 2.2, 3.3 and 3.4 for the sources of every rule.
    /// </summary>
    private static (DateTime? birthDate, int? birthYear)? InterpretDate(string insz, MonthKind monthKind, ChecksumMode mode)
    {
        var yearTwoDigits = ParseDigits(insz, 0, 2);
        var monthField = ParseDigits(insz, 2, 2);
        var day = ParseDigits(insz, 4, 2);
        var year = (mode == ChecksumMode.Before2000 ? 1900 : 2000) + yearTwoDigits;

        // YY 00 with a non-zero day part is the fictitious unknown date (IT000: 01-00-1900 / 01-00-2000), its overflow, or
        // the BIS unknown-year series: no year can be asserted.
        int? yearForUnknownMonth = yearTwoDigits == 0 && day >= 1 ? null : year;

        switch (monthKind)
        {
            case MonthKind.Rn:
                // Unknown month: month 00; on overflow the day part is part of the counter (00-99).
                if (monthField == 0)
                {
                    return (null, yearForUnknownMonth);
                }

                // Known month, unknown day (yyMM00): KSZ practice, the law prescribes YY 00 00. Only the year is exposed.
                if (day == 0)
                {
                    return (null, year);
                }

                return IsValidCalendarDate(year, monthField, day) ? (CalendarDate(year, monthField, day), year) : null;

            case MonthKind.BisCreationDate:
                // The date is the creation date of the number, not a birth date: it must be real, but nothing is exposed.
                return IsValidCalendarDate(year, monthField - 60, day) ? ((DateTime?)null, (int?)null) : null;

            case MonthKind.BisSexUnknown:
            case MonthKind.BisSexKnown:
                var month = monthKind == MonthKind.BisSexUnknown ? monthField - 20 : monthField - 40;

                // KB 8 Feb 1991 Art. 5: unknown day/month => month field 20/40; when the series is exhausted the sixth digit is
                // increased (no upper bound is stated), so any day part is accepted.
                if (month == 0)
                {
                    return (null, yearForUnknownMonth);
                }

                // KSZ practice replaces an unknown day/month by 01, so a known month needs a real calendar date.
                return IsValidCalendarDate(year, month, day) ? (CalendarDate(year, month, day), year) : null;

            default:
                return null;
        }
    }

    /// <summary>
    /// The century follows from the check digits: ordinary checksum = 19xx (18xx is indistinguishable), prefixed 2 = 20xx.
    /// </summary>
    private static ChecksumMode? GetChecksumMode(string insz)
    {
        var baseNumber = long.Parse(insz.Substring(0, 9), NumberStyles.None, CultureInfo.InvariantCulture);
        var check = ParseDigits(insz, 9, 2);

        if (97 - (baseNumber % 97) == check) return ChecksumMode.Before2000;
        if (97 - ((baseNumber + 2000000000L) % 97) == check) return ChecksumMode.After2000;
        return null;
    }

    private static int ParseDigits(string digits, int start, int length) =>
        int.Parse(digits.Substring(start, length), NumberStyles.None, CultureInfo.InvariantCulture);

    /// <summary>
    /// Removes the supported formatting characters and surrounding ASCII whitespace.
    /// </summary>
    private static string Normalize(string input)
    {
        var builder = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            if (c != ' ' && c != '-' && c != '.' && c != '/' && c != '_')
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Trim('\t', '\n', '\v', '\f', '\r');
    }

    /// <summary>
    /// Only the ASCII digits 0-9 count (char.IsDigit and the culture-aware parsers would also accept other scripts and signs).
    /// </summary>
    private static bool IsAllAsciiDigits(string value)
    {
        foreach (var c in value)
        {
            if (c < '0' || c > '9')
            {
                return false;
            }
        }

        return true;
    }
}
