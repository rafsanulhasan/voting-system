using System.Reflection;

using NetArchTest.Rules;

using VotingSystem.Modules.Poll.Domain;

namespace VotingSystem.Tests.Architecture;

/// <summary>
/// Verifies that all concrete types in the Poll module are sealed,
/// as mandated by the coding conventions.
/// </summary>
[TestFixture]
internal sealed class SealedClassTests
{
    private static readonly Assembly _pollAssembly = typeof(Poll).Assembly;

    [Test]
    public void AllConcreteClasses_InPollModule_ShouldBeSealed()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .AreClasses()
            .And()
            .AreNotAbstract()
            .And()
            .DoNotHaveNameMatching("^.*Program$")
            .And()
            .DoNotHaveNameMatching("^_Imports$")
            .Should()
            .BeSealed()
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"The following concrete classes are not sealed: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
