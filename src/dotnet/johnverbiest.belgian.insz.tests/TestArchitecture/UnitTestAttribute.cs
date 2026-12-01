using System;
using System.Collections.Generic;
using System.Reflection;
using AutoFixture;
using AutoFixture.AutoFakeItEasy;
using AutoFixture.Xunit2;
using Xunit;
using Xunit.Sdk;

namespace johnverbiest.belgian.insz.tests.TestArchitecture
{
    /// <summary>
    /// Marks a test whose parameters are supplied by AutoFixture (interfaces are faked with FakeItEasy). Values given to the
    /// attribute pin the first parameters; the rest comes from the fixture:
    /// <c>[Theory, UnitTest]</c> or <c>[Theory] [UnitTest("pinned", 1)] [UnitTest("other", 2)]</c>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class UnitTestAttribute(params object[] values)
        : InlineAutoDataAttribute(new UnitAutoDataAttribute(), values)
    {
        /// <summary>The fixture with every project-wide customization; other attributes build on it.</summary>
        public static IFixture CreateFixture() =>
            new Fixture()
                .Customize(new AutoFakeItEasyCustomization())
                .Customize(new InszNumberCustomization());
    }

    /// <summary>The <see cref="AutoDataAttribute"/> that <see cref="UnitTestAttribute"/> wraps (the base constructor needs one).</summary>
    public class UnitAutoDataAttribute() : AutoDataAttribute(UnitTestAttribute.CreateFixture);

    /// <summary>
    /// Like <see cref="UnitTestAttribute"/>, but the first parameters come from a <c>[MemberData]</c>-style source on the test
    /// class (a static property, field or method), so enumerated cases still get every project-wide customization.
    /// </summary>
    /// <remarks>
    /// This replaces <c>MemberAutoDataAttribute</c>, which with AutoFixture.Xunit2 4.18.1 and xUnit 2.5 runs only the first row of
    /// the source (the other rows are silently skipped). Here every row is completed through the same fixture and yielded.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class MemberDataUnitTestAttribute(string memberName, params object[] parameters) : DataAttribute
    {
        public override IEnumerable<object[]> GetData(MethodInfo testMethod)
        {
            var source = new MemberDataAttribute(memberName, parameters) { MemberType = testMethod.DeclaringType };

            foreach (var row in source.GetData(testMethod))
            {
                // Pins the row's values to the first parameters and lets the fixture create the rest.
                foreach (var values in new RowAutoDataAttribute(row).GetData(testMethod))
                {
                    yield return values;
                }
            }
        }
    }

    // InlineAutoDataAttribute(AutoDataAttribute, params object[]) is protected; calling it from outside would silently bind to
    // InlineAutoDataAttribute(params object[]) and treat the fixture as the first data value.
    internal sealed class RowAutoDataAttribute(object[] row) : InlineAutoDataAttribute(new UnitAutoDataAttribute(), row);
}
