using System.Reflection;

using NetArchTest.Rules;

using VotingSystem.Modules.Poll.Domain;

namespace VotingSystem.Tests.Architecture;

/// <summary>
/// Verifies that all domain events are immutable sealed records,
/// as required by Architectural Invariant #3.
/// </summary>
[TestFixture]
internal sealed class EventImmutabilityTests
{
    private static readonly Assembly _pollAssembly = typeof(Poll).Assembly;

    [Test]
    public void DomainEvents_ShouldBeSealed()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ImplementInterface(typeof(IDomainEvent))
            .Should()
            .BeSealed()
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"All domain events must be sealed to ensure immutability: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void DomainEvents_ShouldBeRecords()
    {
        // Records are identified as types whose name ends with the compiler-generated EqualityContract
        // We use Reflection to verify this since NetArchTest does not expose a `.BeRecord()` predicate.
        IEnumerable<Type> nonRecordEvents = Types.InAssembly(_pollAssembly)
            .GetTypes()
            .Where(t => typeof(IDomainEvent).IsAssignableFrom(t) && t.IsClass)
            .Where(t => t.GetProperty("EqualityContract", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance) is null)
            .ToList();

        nonRecordEvents.ShouldBeEmpty(
            $"All domain events should be records (compiler generates EqualityContract). Failing: {string.Join(", ", nonRecordEvents.Select(t => t.Name))}");
    }

    [Test]
    public void IntegrationEvents_ShouldBeSealed()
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
