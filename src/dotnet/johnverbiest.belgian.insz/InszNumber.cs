using System;
using System.Globalization;

namespace johnverbiest.belgian.insz;

/// <summary>
/// A Belgian INSZ / NISS / Rijksregister / BIS number.
/// </summary>
/// <remarks>
/// <para>
/// Instances are immutable and compare by value. Use <see cref="InszValidator"/> to obtain a validated instance: the derived
/// values (<see cref="IsBis"/>, <see cref="BirthDate"/>, <see cref="BirthYear"/>, <see cref="Sex"/>) are only filled in for a
/// valid number and are <c>null</c> otherwise.
/// </para>
/// <para>
/// A number you construct yourself with <see cref="InszNumber(long)"/> has not been validated
/// (<see cref="HasBeenValidated"/> is <c>false</c>, <see cref="IsValid"/> is <c>null</c>).
/// </para>
/// </remarks>
public sealed class InszNumber : IEquatable<InszNumber>
{
    private const long MaxValue = 99_999_999_999L; // 11 digits

    /// <summary>
    /// Creates an unvalidated number.
    /// </summary>
    /// <param name="value">The number as an integer; leading zeros are not stored (see <see cref="ToString"/>).</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative or has more than 11 digits.</exception>
    public InszNumber(long value)
    {
        if (value < 0 || value > MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "An INSZ number is an integer of at most 11 digits.");
        }

        Value = value;
    }

    private InszNumber(long value, bool isValid, bool? isBis, DateTime? birthDate, int? birthYear, Sex? sex)
    {
        Value = value;
        HasBeenValidated = true;
        IsValid = isValid;
        IsBis = isBis;
        BirthDate = birthDate;
        BirthYear = birthYear;
        Sex = sex;
    }

    internal static InszNumber CreateInvalid(long value) => new InszNumber(value, false, null, null, null, null);

    internal static InszNumber CreateValid(long value, bool isBis, DateTime? birthDate, int? birthYear, Sex sex) =>
        new InszNumber(value, true, isBis, birthDate, birthYear, sex);

    /// <summary>
    /// The number as an integer (leading zeros are not stored, see <see cref="ToString"/>).
    /// </summary>
    public long Value { get; }

    /// <summary>
    /// <c>true</c> when this instance is the result of a validation.
    /// </summary>
    public bool HasBeenValidated { get; }

    /// <summary>
    /// The outcome of the validation, or <c>null</c> when the number has not been validated.
    /// </summary>
    public bool? IsValid { get; }

    /// <summary>
    /// <c>true</c> for a BIS number, <c>false</c> for a Rijksregisternummer; <c>null</c> unless the number is valid.
    /// </summary>
    public bool? IsBis { get; }

    /// <summary>
    /// The birth date, as a calendar date (the time of day is meaningless). <c>null</c> unless the number is valid and encodes a
    /// complete real date; incomplete or unknown dates, and BIS numbers created without basic identification data
    /// (whose date is the creation date of the number), have no birth date.
    /// </summary>
    public DateTime? BirthDate { get; }

    /// <summary>
    /// The birth year, when it can be asserted; <c>null</c> otherwise.
    /// </summary>
    public int? BirthYear { get; }

    /// <summary>
    /// The sex; <c>null</c> unless the number is valid. <see cref="insz.Sex.Unknown"/> when it cannot be derived.
    /// </summary>
    public Sex? Sex { get; }

    /// <summary>
    /// The number as 11 digits, with leading zeros.
    /// </summary>
    public override string ToString() => Value.ToString("D11", CultureInfo.InvariantCulture);

    /// <summary>
    /// The number formatted as <c>YY.MM.DD-SSS.CC</c>, or <c>null</c> when the number is not valid.
    /// </summary>
    public string? ToFormattedString()
    {
        if (IsValid != true)
        {
            return null;
        }

        var s = ToString();
        return $"{s.Substring(0, 2)}.{s.Substring(2, 2)}.{s.Substring(4, 2)}-{s.Substring(6, 3)}.{s.Substring(9, 2)}";
    }

    /// <inheritdoc/>
    public bool Equals(InszNumber? other) =>
        other is not null && Value == other.Value && HasBeenValidated == other.HasBeenValidated && IsValid == other.IsValid;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is InszNumber other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = Value.GetHashCode();
            hash = (hash * 397) ^ HasBeenValidated.GetHashCode();
            hash = (hash * 397) ^ IsValid.GetHashCode();
            return hash;
        }
    }

    /// <summary>Value equality.</summary>
    public static bool operator ==(InszNumber? left, InszNumber? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Value inequality.</summary>
    public static bool operator !=(InszNumber? left, InszNumber? right) => !(left == right);
}
