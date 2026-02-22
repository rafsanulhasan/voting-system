using System.Reflection;

using NetArchTest.Rules;

using VotingSystem.Modules.Poll.Domain;

namespace VotingSystem.Tests.Architecture;

/// <summary>
/// Verifies that domain types in the Poll module have zero framework dependencies,
/// as required by Architectural Invariant #5 and ADR-002.
/// </summary>
[TestFixture]
internal sealed class DomainPurityTests
{
    private static readonly Assembly _pollAssembly = typeof(Poll).Assembly;

    [Test]
    public void DomainTypes_ShouldNotDependOn_AspNetCore()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespaceContaining(".Domain")
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Domain types must not reference ASP.NET Core: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void DomainTypes_ShouldNotDependOn_Wolverine()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespaceContaining(".Domain")
            .ShouldNot()
            .HaveDependencyOnAny("Wolverine", "WolverineFx")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Domain types must not reference Wolverine: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void DomainTypes_ShouldNotDependOn_Marten()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespaceContaining(".Domain")
            .ShouldNot()
            .HaveDependencyOnAny("Marten", "Npgsql")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Domain types must not reference Marten or Npgsql: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void DomainTypes_ShouldNotDependOn_Redis()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespaceContaining(".Domain")
            .ShouldNot()
            .HaveDependencyOnAny("StackExchange.Redis", "ZiggyCreatures.FusionCache")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Domain types must not reference Redis or FusionCache: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void DomainTypes_ShouldNotDependOn_EntityFramework()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespaceContaining(".Domain")
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Domain types must not reference EF Core: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
