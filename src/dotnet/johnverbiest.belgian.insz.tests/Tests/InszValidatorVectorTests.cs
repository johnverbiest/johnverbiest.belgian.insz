using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using johnverbiest.belgian.insz.tests.TestArchitecture;
using Xunit;

namespace johnverbiest.belgian.insz.tests.Tests
{
    // Runs the shared JSON vectors (test-vectors/), the contract that the TypeScript package also has to meet.
    public class InszValidatorVectorTests
    {
        public static IEnumerable<object[]> AllVectors => TestVectors.All;

        public static IEnumerable<object[]> VectorsWithExpectedErrors => TestVectors.WithExpectedErrors;

        [Theory, MemberDataUnitTest(nameof(AllVectors))]
        public void Validate_WhenGivenAVector_ReturnsTheExpectedVerdict(TestCase testCase, InszValidator sut)
        {
            var result = sut.Validate(testCase.Input);

            result.IsValid.Should().Be(testCase.Expected.IsValid ?? false, because: testCase.Because);
            result.ValidationErrors.Any().Should().Be(!result.IsValid, because: "a result is invalid exactly when it lists errors");
        }

        [Theory, MemberDataUnitTest(nameof(VectorsWithExpectedErrors))]
        public void Validate_WhenGivenAVectorWithErrors_ReturnsExactlyTheExpectedErrors(TestCase testCase, InszValidator sut)
        {
            var result = sut.Validate(testCase.Input);

            result.ValidationErrors.Select(error => error.ToString()).Should()
                .BeEquivalentTo(testCase.Expected.Errors!, because: testCase.Because);
        }
    }
}
