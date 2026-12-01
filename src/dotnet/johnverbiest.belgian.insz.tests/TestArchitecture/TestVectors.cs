using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace johnverbiest.belgian.insz.tests.TestArchitecture
{
    /// <summary>
    /// The shared JSON test vectors in <c>test-vectors/</c>, as sources for <c>[MemberDataUnitTest]</c>
    /// (expose one from the test class: <c>public static IEnumerable&lt;object[]&gt; Vectors =&gt; TestVectors.All;</c>).
    /// </summary>
    public static class TestVectors
    {
        private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

        public static IEnumerable<object[]> Pre2000Rn => Load("pre2000-rn-tests.json");
        public static IEnumerable<object[]> Post2000Rn => Load("post2000-rn-tests.json");
        public static IEnumerable<object[]> Pre2000Bis => Load("pre2000-bis-tests.json");
        public static IEnumerable<object[]> Post2000Bis => Load("post2000-bis-tests.json");
        public static IEnumerable<object[]> ValidationErrors => Load("validation-errors-tests.json");

        /// <summary>Every vector of every file, for tests that apply to all of them.</summary>
        public static IEnumerable<object[]> All =>
            Pre2000Rn.Concat(Post2000Rn).Concat(Pre2000Bis).Concat(Post2000Bis).Concat(ValidationErrors);

        /// <summary>Every case that lists the exact validation errors it expects.</summary>
        public static IEnumerable<object[]> WithExpectedErrors => All.Where(row => ((TestCase)row[0]).Expected.Errors != null);

        /// <summary>Every case that is expected to be a valid number: the cases that have derived values to check.</summary>
        public static IEnumerable<object[]> Valid => All.Where(row => ((TestCase)row[0]).Expected.IsValid == true);

        private static IEnumerable<object[]> Load(string fileName)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "test-vectors", fileName);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Test vector not found: {path}. It must be copied to the output directory.");
            }

            using var stream = File.OpenRead(path);
            var vector = JsonSerializer.Deserialize<TestVector>(stream, Options)
                         ?? throw new InvalidOperationException($"{path} is empty.");

            return vector.TestCases
                .Select(c => new object[] { c with { Name = c.Name ?? vector.Name, Description = c.Description ?? vector.Description } })
                .ToList();
        }
    }
}
