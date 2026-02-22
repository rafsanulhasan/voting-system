using System.Reflection;

using NetArchTest.Rules;

using VotingSystem.Modules.Poll.Domain;

namespace VotingSystem.Tests.Architecture;

/// <summary>
/// Enforces naming conventions across the Poll module,
/// as mandated by the coding conventions and ADR-002.
/// </summary>
[TestFixture]
internal sealed class NamingConventionTests
{
    private static readonly Assembly _pollAssembly = typeof(Poll).Assembly;

    [Test]
    public void DomainEvents_ShouldImplementIDomainEvent_AndBeSealed()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ImplementInterface(typeof(IDomainEvent))
            .Should()
            .BeSealed()
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"All domain events must be sealed: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void MessageHandlers_InInfrastructure_ShouldEndWithHandler()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Infrastructure")
            .And()
            .AreClasses()
            .And()
            .AreNotAbstract()
            .Should()
            .HaveNameEndingWith("Handler", StringComparison.Ordinal)
            .Or()
            .HaveNameEndingWith("Projection", StringComparison.Ordinal)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"All infrastructure types must end with 'Handler' or 'Projection': {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void PresentationTypes_ShouldEndWithEndpointOrEndpoints()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Presentation")
            .And()
            .AreClasses()
            .And()
            .AreNotAbstract()
            .And()
            .DoNotHaveNameEndingWith("Request", StringComparison.Ordinal)
            .And()
            .DoNotHaveNameEndingWith("Response", StringComparison.Ordinal)
            .Should()
            .HaveNameEndingWith("Endpoint", StringComparison.Ordinal)
            .Or()
            .HaveNameMatching("Endpoints")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"All presentation types must end with 'Endpoint' or 'Endpoints': {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void IntegrationEvents_ShouldImplementIIntegrationEvent_AndBeSealed()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ImplementInterface(typeof(IIntegrationEvent))
            .Should()
            .BeSealed()
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"All integration events must be sealed: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
