using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.ValueObjects;
using VotingSystem.Tests.Shared.TestData;

namespace VotingSystem.Tests.Polls.Unit;

/// <summary>
/// Unit tests for the PollCreated domain event record.
/// Verifies structural properties (immutability, equality, deconstruction).
/// </summary>
[TestFixture]
internal sealed class PollCreatedTests
{
    private Faker _faker = new();

    [SetUp]
    public void SetUp() => _faker = new();

    [Test]
    public void PollCreated_WithSameValues_AreEqual()
    {
        PollId id = PollId.New();
        string name = _faker.Lorem.Sentence(3);
        string question = _faker.Lorem.Sentence(8);
        DateTimeOffset createdAt = DateTimeOffset.UtcNow;

        PollCreated first = new(id, name, question, createdAt);
        PollCreated second = new(id, name, question, createdAt);

        first.ShouldBe(second);
    }

    [Test]
    public void PollCreated_WithDifferentId_AreNotEqual()
    {
        PollCreated first = PollFakers.BuildPollCreated();
        PollCreated second = first with { Id = PollId.New() };

        first.ShouldNotBe(second);
    }

    [Test]
    public void PollCreated_ImplementsIDomainEvent()
    {
        PollCreated @event = PollFakers.BuildPollCreated();

        @event.ShouldBeAssignableTo<IDomainEvent>();
    }

    [Test]
    public void PollCreated_ImplementsIIntegrationEvent()
    {
        PollCreated @event = PollFakers.BuildPollCreated();

        @event.ShouldBeAssignableTo<IIntegrationEvent>();
    }

    [Test]
    public void PollCreated_AllProperties_AreReadable()
    {
        PollId id = PollId.New();
        string name = _faker.Lorem.Sentence(3);
        string question = _faker.Lorem.Sentence(8);
        DateTimeOffset createdAt = _faker.Date.RecentOffset();

        PollCreated @event = new(id, name, question, createdAt);

        @event.Id.ShouldBe(id);
        @event.Name.ShouldBe(name);
        @event.Question.ShouldBe(question);
        @event.CreatedAt.ShouldBe(createdAt);
    }

    [Test]
    public void PollUpdated_ImplementsIDomainEventAndIIntegrationEvent()
    {
        PollUpdated @event = PollFakers.PollUpdatedFaker.Generate();

        @event.ShouldBeAssignableTo<IDomainEvent>();
        @event.ShouldBeAssignableTo<IIntegrationEvent>();
    }

    [Test]
    public void PollDeleted_ImplementsIDomainEventAndIIntegrationEvent()
    {
        PollDeleted @event = PollFakers.PollDeletedFaker.Generate();

        @event.ShouldBeAssignableTo<IDomainEvent>();
        @event.ShouldBeAssignableTo<IIntegrationEvent>();
    }
}
