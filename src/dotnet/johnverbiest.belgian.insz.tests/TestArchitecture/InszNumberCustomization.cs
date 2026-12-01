using System;
using AutoFixture;

namespace johnverbiest.belgian.insz.tests.TestArchitecture
{
    /// <summary>
    /// An <see cref="InszNumber"/> can only hold an integer of at most 11 digits, so AutoFixture's random <c>long</c> would make the
    /// constructor throw. This builds an unvalidated number with a random value in the allowed range.
    /// </summary>
    public class InszNumberCustomization : ICustomization
    {
        public void Customize(IFixture fixture) =>
            fixture.Customize<InszNumber>(composer => composer.FromFactory(() =>
                new InszNumber(Math.Abs((long)fixture.Create<int>()))));
    }
}
