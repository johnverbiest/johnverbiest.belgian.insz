using System;
using AwesomeAssertions;
using johnverbiest.belgian.insz.tests.TestArchitecture;
using Xunit;

namespace johnverbiest.belgian.insz.tests.Tests
{
    public class InszNumberTests
    {
        [Theory, UnitTest]
        public void Constructor_WhenValueFits_CreatesAnUnvalidatedNumber(InszNumber template)
        {
            var number = new InszNumber(template.Value);

            number.Value.Should().Be(template.Value);
            number.HasBeenValidated.Should().BeFalse();
            number.IsValid.Should().BeNull();
            number.IsBis.Should().BeNull();
            number.BirthDate.Should().BeNull();
            number.BirthYear.Should().BeNull();
            number.Sex.Should().BeNull();
            number.ToFormattedString().Should().BeNull();
        }

        [Fact]
        public void ToString_WhenValueHasFewerThanElevenDigits_PadsWithLeadingZeros()
        {
            new InszNumber(10100105L).ToString().Should().Be("00010100105");
        }

        [Theory]
        [UnitTest(-1L)]
        [UnitTest(100000000000L)]
        [UnitTest(long.MinValue)]
        [UnitTest(long.MaxValue)]
        public void Constructor_WhenValueIsNegativeOrHasMoreThanElevenDigits_Throws(long value)
        {
            Action act = () => new InszNumber(value);

            act.Should().Throw<ArgumentOutOfRangeException>();
        }

        [Theory, UnitTest]
        public void Equals_WhenValuesAreEqual_IsTrueForEveryComparison(InszNumber number)
        {
            var same = new InszNumber(number.Value);

            (number == same).Should().BeTrue();
            number.Equals(same).Should().BeTrue();
            number.Equals((object)same).Should().BeTrue();
            number.GetHashCode().Should().Be(same.GetHashCode());
        }

        [Theory, UnitTest]
        public void Equals_WhenOnlyOneNumberHasBeenValidated_IsFalse(InszValidator sut)
        {
            var validated = sut.Validate("85073003328").InszNumber!;

            (validated != new InszNumber(85073003328L)).Should().BeTrue();
        }

        [Theory, UnitTest]
        public void Equals_WhenValuesDiffer_IsFalse(InszNumber number)
        {
            var other = new InszNumber(number.Value == 0 ? 1 : number.Value - 1);

            (number != other).Should().BeTrue();
            number.Equals(null).Should().BeFalse();
            (number == null).Should().BeFalse();
        }
    }
}
