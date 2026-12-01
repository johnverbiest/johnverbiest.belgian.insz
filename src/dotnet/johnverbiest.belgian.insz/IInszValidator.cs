namespace johnverbiest.belgian.insz;

/// <summary>
/// Validates Belgian INSZ / NISS numbers (Rijksregisternummer and BIS). Useful for dependency injection and mocking.
/// </summary>
/// <remarks>
/// No overload throws for bad input: a <c>null</c> argument, a negative number, a string that contains anything but digits
/// and the supported separators, or a number of the wrong length is reported through <see cref="InszValidationResult"/>.
/// </remarks>
public interface IInszValidator
{
    /// <summary>
    /// Validates an INSZ number given as a string.
    /// </summary>
    /// <param name="inszString">
    /// The number. Spaces, <c>-</c>, <c>.</c>, <c>/</c> and <c>_</c> are ignored anywhere, and surrounding whitespace
    /// (tab, line feed, carriage return) is trimmed; every other character must be one of the digits 0-9.
    /// </param>
    /// <returns>The validation result.</returns>
    InszValidationResult Validate(string? inszString);

    /// <summary>
    /// Validates an INSZ number given as an integer. The number is padded with leading zeros to 11 digits.
    /// </summary>
    /// <param name="inszNumber">The number; a negative value is reported as <see cref="ValidationError.InputIsNotANumber"/>.</param>
    /// <returns>The validation result.</returns>
    InszValidationResult Validate(long inszNumber);

    /// <summary>
    /// Validates an <see cref="InszNumber"/> by its value.
    /// </summary>
    /// <param name="inszNumber">The number; <c>null</c> is reported as <see cref="ValidationError.InputIsNotANumber"/>.</param>
    /// <returns>The validation result.</returns>
    InszValidationResult Validate(InszNumber? inszNumber);
}
