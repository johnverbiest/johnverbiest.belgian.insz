#nullable enable

using System;
using System.Globalization;
using System.Linq;
using AwesomeAssertions;
using johnverbiest.belgian.insz.tests.TestArchitecture;
using Xunit;

namespace johnverbiest.belgian.insz.tests.Tests
{
    // Input handling and the overloads: what the shared JSON vectors cannot express (null, long, InszNumber, culture).
    public class InszValidatorInputTests
    {
        private const string Valid = "85073003328";        // RN, 1985-07-30, male
        private const string BadChecksum = "85073003329";

        [Theory, UnitTest]
        public void Validate_WhenStringIsNull_ReturnsInputIsNotANumber(InszValidator sut)
        {
            var result = sut.Validate((string?)null);

            result.IsValid.Should().BeFalse();
            result.ValidationErrors.Should().Equal(ValidationError.InputIsNotANumber);
            result.InszNumber.Should().BeNull();
        }

        [Theory, UnitTest]
        public void Validate_WhenInszNumberIsNull_ReturnsInputIsNotANumber(InszValidator sut)
        {
            var result = sut.Validate((InszNumber?)null);

            result.ValidationErrors.Should().Equal(ValidationError.InputIsNotANumber);
        }

        [Theory]
        [UnitTest("5")]
        [UnitTest("12")]
        [UnitTest("1234")]
        [UnitTest("1234567")]
        [UnitTest("12345678")]
        [UnitTest("123456789")]
        [UnitTest("1234567890")]
        [UnitTest("123456789012")]
        [UnitTest("")]
        public void Validate_WhenLengthIsNotElevenDigits_ReturnsOnlyInputIsWrongLength(string input, InszValidator sut)
        {
            var result = sut.Validate(input);

            result.IsValid.Should().BeFalse();
            result.ValidationErrors.Should().Equal(ValidationError.InputIsWrongLength);
            result.InszNumber.Should().BeNull();
        }

        [Theory]
        [UnitTest("+0000356355")]           // long.TryParse used to accept a leading plus sign
        [UnitTest("+85073003328")]
        [UnitTest("8507300332x")]
        [UnitTest("85073003328+")]
        [UnitTest("８５０７３００３３２８")]   // full-width digits
        [UnitTest("٨٥٠٧٣٠٠٣٣٢٨")]             // Arabic-Indic digits
        [UnitTest(" 85073003328")]       // a no-break space is not trimmed
        public void Validate_WhenInputHasACharacterThatIsNotAnAsciiDigit_ReturnsInputIsNotANumber(string input, InszValidator sut)
        {
            var result = sut.Validate(input);

            result.IsValid.Should().BeFalse();
            result.ValidationErrors.Should().Equal(ValidationError.InputIsNotANumber);
        }

        [Theory]
        [UnitTest("en-US")]
        [UnitTest("sv-SE")]   // uses U+2212 as the negative sign
        [UnitTest("ar-SA")]
        [UnitTest("fr-BE")]
        [UnitTest("nl-BE")]
        public void Validate_WhenCurrentCultureChanges_GivesTheSameResults(string cultureName, InszValidator sut)
        {
            var original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(cultureName);

                sut.Validate(Valid).IsValid.Should().BeTrue();
                sut.Validate(85073003328L).IsValid.Should().BeTrue();
                sut.Validate(Valid).InszNumber!.ToString().Should().Be(Valid);
                sut.Validate("−8507300332").ValidationErrors.Should().Equal(ValidationError.InputIsNotANumber);
                sut.Validate("+0000356355").ValidationErrors.Should().Equal(ValidationError.InputIsNotANumber);
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Theory, UnitTest]
        public void Validate_WhenLongHasFewerThanElevenDigits_PadsWithLeadingZeros(InszValidator sut)
        {
            // 00 01 01 001 05: a valid post-2000 RN whose numeric value has only 8 digits
            var result = sut.Validate(10100105L);

            result.IsValid.Should().BeTrue();
            result.InszNumber!.ToString().Should().Be("00010100105");
        }

        [Theory]
        [UnitTest(-1L)]
        [UnitTest(-85073003328L)]   // used to validate as its absolute value
        [UnitTest(long.MinValue)]
        public void Validate_WhenLongIsNegative_ReturnsInputIsNotANumber(long value, InszValidator sut)
        {
            var result = sut.Validate(value);

            result.IsValid.Should().BeFalse();
            result.ValidationErrors.Should().Equal(ValidationError.InputIsNotANumber);
        }

        [Theory]
        [UnitTest(123456789012L)]
        [UnitTest(long.MaxValue)]
        public void Validate_WhenLongHasMoreThanElevenDigits_ReturnsInputIsWrongLength(long value, InszValidator sut)
        {
            sut.Validate(value).ValidationErrors.Should().Equal(ValidationError.InputIsWrongLength);
        }

        [Theory, UnitTest]
        public void Validate_WhenGivenAnInszNumber_ValidatesItByValue(InszValidator sut)
        {
            var validated = sut.Validate(Valid).InszNumber!;

            sut.Validate(validated).IsValid.Should().BeTrue();
            sut.Validate(new InszNumber(85073003329L)).ValidationErrors.Should().Equal(ValidationError.ChecksumIsInvalid);
        }

        [Theory, UnitTest]
        public void Validate_WhenGivenTheSameNumberInEveryForm_ReturnsEqualNumbers(InszValidator sut)
        {
            var results = new[]
            {
                sut.Validate(Valid),
                sut.Validate("85.07.30-033.28"),
                sut.Validate(85073003328L),
                sut.Validate(new InszNumber(85073003328L)),
                InszValidator.ValidateInsz(Valid),
            };

            results.Select(result => result.IsValid).Should().AllBeEquivalentTo(true);
            results.Select(result => result.InszNumber).Should().AllBeEquivalentTo(results[0].InszNumber);
        }

        [Theory, UnitTest]
        public void Validate_WhenChecksumIsWrong_ReturnsTheNumberFlaggedAsInvalid(InszValidator sut)
        {
            var result = sut.Validate(BadChecksum);

            result.ValidationErrors.Should().Equal(ValidationError.ChecksumIsInvalid);
            result.InszNumber.Should().NotBeNull();
            result.InszNumber!.Value.Should().Be(85073003329L);
            result.InszNumber.HasBeenValidated.Should().BeTrue();
            result.InszNumber.IsValid.Should().BeFalse();
        }

        [Theory, UnitTest]
        public void Validate_WhenNumberIsInvalid_ExposesNoDerivedValues(InszValidator sut)
        {
            var number = sut.Validate(BadChecksum).InszNumber!;

            number.IsBis.Should().BeNull();
            number.BirthDate.Should().BeNull();
            number.BirthYear.Should().BeNull();
            number.Sex.Should().BeNull();
            number.ToFormattedString().Should().BeNull();
        }

        [Theory, UnitTest]
        public void Validate_WhenNumberIsValid_ExposesEverything(InszValidator sut)
        {
            var number = sut.Validate(Valid).InszNumber!;

            number.IsValid.Should().BeTrue();
            number.IsBis.Should().BeFalse();
            number.BirthDate.Should().Be(new DateTime(1985, 7, 30));
            number.BirthYear.Should().Be(1985);
            number.Sex.Should().Be(Sex.Male);
            number.ToFormattedString().Should().Be("85.07.30-033.28");
            number.ToString().Should().Be(Valid);
        }
    }
}
