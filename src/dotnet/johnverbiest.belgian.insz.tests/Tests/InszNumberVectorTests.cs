using System.Collections.Generic;
using AwesomeAssertions;
using johnverbiest.belgian.insz.tests.TestArchitecture;
using Xunit;

namespace johnverbiest.belgian.insz.tests.Tests
{
    // The values derived from every valid shared vector. A value the vector does not list is expected to be null.
    public class InszNumberVectorTests
    {
        public static IEnumerable<object[]> ValidVectors => TestVectors.Valid;

        [Theory, MemberDataUnitTest(nameof(ValidVectors))]
        public void Validate_WhenGivenAValidVector_ExposesTheExpectedBirthDate(TestCase testCase, InszValidator sut)
        {
            var number = sut.Validate(testCase.Input).InszNumber!;

            if (testCase.Expected.BirthDateTime is { } expected)
            {
                number.BirthDate.Should().NotBeNull(because: testCase.Because);
                number.BirthDate!.Value.Date.Should().Be(expected.Date, because: testCase.Because);
            }
            else
            {
                number.BirthDate.Should().BeNull(because: testCase.Because);
            }
        }

        [Theory, MemberDataUnitTest(nameof(ValidVectors))]
        public void Validate_WhenGivenAValidVector_ExposesTheExpectedBirthYear(TestCase testCase, InszValidator sut)
        {
            var number = sut.Validate(testCase.Input).InszNumber!;

            number.BirthYear.Should().Be(testCase.Expected.BirthYear, because: testCase.Because);
        }

        [Theory, MemberDataUnitTest(nameof(ValidVectors))]
        public void Validate_WhenGivenAValidVector_ExposesTheExpectedBisFlag(TestCase testCase, InszValidator sut)
        {
            var number = sut.Validate(testCase.Input).InszNumber!;

            number.IsBis.Should().Be(testCase.Expected.IsBis, because: testCase.Because);
        }

        [Theory, MemberDataUnitTest(nameof(ValidVectors))]
        public void Validate_WhenGivenAValidVector_ExposesTheExpectedSex(TestCase testCase, InszValidator sut)
        {
            var number = sut.Validate(testCase.Input).InszNumber!;

            number.Sex.Should().Be(testCase.Expected.SexEnum, because: testCase.Because);
        }
    }
}
