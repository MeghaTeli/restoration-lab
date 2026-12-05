// Assets/Tests/EditMode/ParityTests.cs
// The C# rules must give exactly the solution the Python validator wrote to expected.json.
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class ParityTests
    {
        [Test] public void EveryCase_MatchesPythonValidator()
        {
            var expected = CaseLoader.ParseExpected(TestCases.Text("expected"));
            foreach (var id in TestCases.Catalog())
            {
                Assert.IsTrue(expected.ContainsKey(id), "expected.json has no " + id);
                Assert.AreEqual(expected[id], CaseRules.Solution(TestCases.Load(id)), id);
            }
        }
    }
}
