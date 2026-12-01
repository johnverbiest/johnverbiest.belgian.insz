namespace johnverbiest.belgian.insz;

/// <summary>
/// Defines validation error types that can occur during INSZ (Belgian national number) validation.
/// </summary>
public enum ValidationError
{
    /// <summary>
    /// The input is not a number: it is <c>null</c>, negative, or contains a character that is neither one of the digits 0-9
    /// nor a supported formatting character (space, <c>-</c>, <c>.</c>, <c>/</c>, <c>_</c>). Signs and non-ASCII digits are not accepted.
    /// </summary>
    InputIsNotANumber,
    
    /// <summary>
    /// The check digits do not match (neither the ordinary nor the 2000+ checksum).
    /// </summary>
    ChecksumIsInvalid,
    
    /// <summary>
    /// The input does not consist of exactly 11 digits. No other check is performed in that case.
    /// </summary>
    InputIsWrongLength,
    
    /// <summary>
    /// The first six digits are not a valid encoding of a date (YYMMDD). Only reported when the check digits are valid,
    /// because the century is derived from the checksum.
    /// </summary>
    DateIsInvalid,
    
    /// <summary>
    /// The sequence number (digits 7 to 9) is invalid: 000 and 999 are never assigned for a Rijksregisternummer.
    /// BIS numbers may use any sequence number.
    /// </summary>
    InvalidSequenceNumber
}