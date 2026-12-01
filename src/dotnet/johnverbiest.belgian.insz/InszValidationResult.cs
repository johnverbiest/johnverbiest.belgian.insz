using System;
using System.Collections.Generic;

namespace johnverbiest.belgian.insz;

/// <summary>
/// The result of validating an INSZ number.
/// </summary>
public record InszValidationResult
{
    /// <summary>
    /// <c>true</c> when the input is a valid INSZ number.
    /// </summary>
    public bool IsValid { get; init; }

    /// <summary>
    /// The parsed number. Present as soon as the input consists of exactly 11 digits (flagged invalid when a check fails);
    /// <c>null</c> when the input is not a number or has the wrong length.
    /// </summary>
    public InszNumber? InszNumber { get; init; }

    /// <summary>
    /// All errors found, in the order checksum, date, sequence number. Empty for a valid number.
    /// </summary>
    public IReadOnlyList<ValidationError> ValidationErrors { get; init; } = Array.Empty<ValidationError>();

    internal static InszValidationResult Invalid(InszNumber? inszNumber, params ValidationError[] errors) => new InszValidationResult
    {
        ValidationErrors = errors,
        InszNumber = inszNumber,
        IsValid = false,
    };

    internal static InszValidationResult Valid(InszNumber inszNumber) => new InszValidationResult
    {
        InszNumber = inszNumber,
        IsValid = true,
    };
}
