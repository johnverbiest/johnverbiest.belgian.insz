#nullable enable

namespace johnverbiest.belgian.insz.tests.TestArchitecture
{
    /// <summary>One case of a shared JSON test vector (the contract both the .NET and the TypeScript package must meet).</summary>
    public sealed record TestCase(
        string? TestName,
        string? TestDescription,
        string Input,
        Expected Expected,
        string Because,
        string? Name = null,
        string? Description = null
    )
    {
        /// <summary>Shown as the display name of the test in the runner.</summary>
        public override string ToString() => $"{TestName ?? "Unnamed"} [{Input.Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t")}]";
    }

    /// <summary>A shared JSON test vector file.</summary>
    public sealed record TestVector(string? Name, string? Description, TestCase[] TestCases);
}
