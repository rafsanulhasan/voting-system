using System.Reflection;

using NetArchTest.Rules;

using VotingSystem.Modules.Poll.Domain;

namespace VotingSystem.Tests.Architecture;

/// <summary>
/// Verifies that Clean Architecture dependency rules are respected within the Poll slice,
/// as mandated by ADR-002 and Architectural Invariant #5.
/// </summary>
[TestFixture]
internal sealed class DependencyRuleTests
{
    private static readonly Assembly _pollAssembly = typeof(Poll).Assembly;

    [Test]
    public void Domain_ShouldNotDependOn_Application()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Domain")
            .ShouldNot()
            .HaveDependencyOnAny(
                "VotingSystem.Modules.Poll.Application",
                "VotingSystem.Modules.Poll.Infrastructure",
                "VotingSystem.Modules.Poll.Presentation")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Domain must not depend on outer layers: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void Domain_ShouldNotDependOn_Infrastructure()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Domain")
            .ShouldNot()
            .HaveDependencyOnAny(
                "Marten",
                "Wolverine",
                "WolverineFx",
                "StackExchange.Redis")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Domain must have zero framework dependencies: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void Application_ShouldNotDependOn_Infrastructure()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Application")
            .ShouldNot()
            .HaveDependencyOnAny(
                "VotingSystem.Modules.Poll.Infrastructure",
                "VotingSystem.Modules.Poll.Presentation")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Application must not depend on Infrastructure or Presentation: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void Presentation_ShouldNotDependOn_Infrastructure()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Presentation")
            .ShouldNot()
            .HaveDependencyOn("VotingSystem.Modules.Poll.Infrastructure")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Presentation must not depend on Infrastructure: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
