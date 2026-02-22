using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Modules.Poll.Infrastructure;
using VotingSystem.Tests.Shared.TestData;

namespace VotingSystem.Tests.Polls.Unit;

/// <summary>
/// Unit tests for <see cref="PollCrudInlineProjection"/>.
/// Covers Create and both Apply overloads.
/// </summary>
[TestFixture]
internal sealed class PollCrudInlineProjectionTests
{
    private Faker _faker = new();

    [SetUp]
    public void SetUp() => _faker = new();

    // ── Create ────────────────────────────────────────────────────────────

    [Test]
    public void Create_FromPollCreated_MapsAllFields()
    {
        PollCreated @event = PollFakers.BuildPollCreated();

        PollCrudReadModel readModel = PollCrudInlineProjection.Create(@event);

        readModel.Id.ShouldBe((Guid)@event.Id);
        readModel.Name.ShouldBe(@event.Name);
        readModel.Question.ShouldBe(@event.Question);
        readModel.CreatedAt.ShouldBe(@event.CreatedAt);
        readModel.IsDeleted.ShouldBeFalse();
        readModel.DeletedAt.ShouldBeNull();
        readModel.UpdatedAt.ShouldBeNull();
    }

    [Test]
    public void Create_FromPollCreated_HasEmptyAnswersList()
    {
        PollCreated @event = PollFakers.BuildPollCreated();

        PollCrudReadModel readModel = PollCrudInlineProjection.Create(@event);

        readModel.Answers.ShouldBeEmpty();
    }

    // ── Apply(PollUpdated) ────────────────────────────────────────────────

    [Test]
    public void Apply_PollUpdated_UpdatesNameAndQuestion()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        PollCrudReadModel existing = PollCrudInlineProjection.Create(created);

        string newName = _faker.Lorem.Sentence(3);
        string newQuestion = _faker.Lorem.Sentence(8);
        DateTimeOffset updatedAt = _faker.Date.RecentOffset();
        PollUpdated updated = new(created.Id, newName, newQuestion, updatedAt);

        PollCrudReadModel result = PollCrudInlineProjection.Apply(updated, existing);

        result.Name.ShouldBe(newName);
        result.Question.ShouldBe(newQuestion);
        result.UpdatedAt.ShouldBe(updatedAt);
    }

    [Test]
    public void Apply_PollUpdated_PreservesIdCreatedAtAndDeletedState()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        PollCrudReadModel existing = PollCrudInlineProjection.Create(created);

        PollUpdated updated = new(created.Id, _faker.Lorem.Sentence(3), _faker.Lorem.Sentence(8), DateTimeOffset.UtcNow);

        PollCrudReadModel result = PollCrudInlineProjection.Apply(updated, existing);

        result.Id.ShouldBe(created.Id.Value);
        result.CreatedAt.ShouldBe(created.CreatedAt);
        result.IsDeleted.ShouldBeFalse();
    }

    [Test]
    public void Apply_PollUpdated_ReturnsNewInstance_OriginalIsUnchanged()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        PollCrudReadModel existing = PollCrudInlineProjection.Create(created);
        string originalName = existing.Name;

        PollUpdated updated = new(created.Id, _faker.Lorem.Sentence(3), _faker.Lorem.Sentence(8), DateTimeOffset.UtcNow);
        PollCrudReadModel result = PollCrudInlineProjection.Apply(updated, existing);

        existing.Name.ShouldBe(originalName);
        result.ShouldNotBeSameAs(existing);
    }

    // ── Apply(PollDeleted) ────────────────────────────────────────────────

    [Test]
    public void Apply_PollDeleted_SetsIsDeletedAndDeletedAt()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        PollCrudReadModel existing = PollCrudInlineProjection.Create(created);

        DateTimeOffset deletedAt = _faker.Date.RecentOffset();
        PollDeleted deleted = new(created.Id, deletedAt);

        PollCrudReadModel result = PollCrudInlineProjection.Apply(deleted, existing);

        result.IsDeleted.ShouldBeTrue();
        result.DeletedAt.ShouldBe(deletedAt);
    }

    [Test]
    public void Apply_PollDeleted_PreservesOtherData()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        PollCrudReadModel existing = PollCrudInlineProjection.Create(created);

        PollDeleted deleted = new(created.Id, DateTimeOffset.UtcNow);
        PollCrudReadModel result = PollCrudInlineProjection.Apply(deleted, existing);

        result.Id.ShouldBe(existing.Id);
        result.Name.ShouldBe(existing.Name);
        result.Question.ShouldBe(existing.Question);
        result.CreatedAt.ShouldBe(existing.CreatedAt);
    }

    [Test]
    public void Apply_PollDeleted_ReturnsNewInstance_OriginalIsUnchanged()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        PollCrudReadModel existing = PollCrudInlineProjection.Create(created);

        PollDeleted deleted = new(created.Id, DateTimeOffset.UtcNow);
        PollCrudReadModel result = PollCrudInlineProjection.Apply(deleted, existing);

        existing.IsDeleted.ShouldBeFalse();
        result.ShouldNotBeSameAs(existing);
    }
}
