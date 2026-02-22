using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.ValueObjects;
using VotingSystem.Tests.Shared.TestData;

namespace VotingSystem.Tests.Polls.Unit;

/// <summary>
/// Unit tests for the Poll aggregate root.
/// Covers all Apply() overloads and the static factory method.
/// </summary>
[TestFixture]
internal sealed class PollTests
{
    private Faker _faker = new();

    [SetUp]
    public void SetUp() => _faker = new();

    // ── Create ────────────────────────────────────────────────────────────

    [Test]
    public void Create_WithValidName_ReturnsPollWithName()
    {
        string name = _faker.Lorem.Sentence(3);

        Poll poll = Poll.Create(name);

        poll.Name.ShouldBe(name);
    }

    [Test]
    public void Create_Always_AssignsNewGuidV7Id()
    {
        Poll poll = Poll.Create(_faker.Lorem.Sentence(2));

        ((Guid)poll.Id).ShouldNotBe(Guid.Empty);
        ((Guid)poll.Id).Version.ShouldBe(7);
    }

    // ── Apply(PollCreated) ────────────────────────────────────────────────

    [Test]
    public void Apply_PollCreated_SetsAllProperties()
    {
        PollCreated @event = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");

        poll.Apply(@event);

        poll.Id.ShouldBe(@event.Id);
        poll.Name.ShouldBe(@event.Name);
        poll.Question.ShouldBe(@event.Question);
        poll.CreatedAt.ShouldBe(@event.CreatedAt);
        poll.IsDeleted.ShouldBeFalse();
        poll.DeletedAt.ShouldBeNull();
    }

    [Test]
    public void Apply_PollCreated_WhenNull_DoesNotThrow()
    {
        Poll poll = Poll.Create("initial");

        Action act = () => poll.Apply((PollCreated)null!);

        act.ShouldNotThrow();
    }

    // ── Apply(PollStarted) ────────────────────────────────────────────────

    [Test]
    public void Apply_PollStarted_SetsStartedAt()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);

        DateTimeOffset startedAt = _faker.Date.RecentOffset();
        PollStarted started = new(created.Id, startedAt);

        poll.Apply(started);

        poll.StartedAt.ShouldBe(startedAt);
    }

    [Test]
    public void Apply_PollStarted_WithDifferentId_DoesNotSetStartedAt()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);

        PollStarted started = new(PollId.New(), DateTimeOffset.UtcNow);

        poll.Apply(started);

        poll.StartedAt.ShouldBeNull();
    }

    [Test]
    public void Apply_PollStarted_WhenNull_DoesNotThrow()
    {
        Poll poll = Poll.Create("initial");

        Action act = () => poll.Apply((PollStarted)null!);

        act.ShouldNotThrow();
    }

    // ── Apply(PollEnded) ──────────────────────────────────────────────────

    [Test]
    public void Apply_PollEnded_SetsEndedAt()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);

        DateTimeOffset endedAt = _faker.Date.RecentOffset();
        PollEnded ended = new(created.Id, endedAt);

        poll.Apply(ended);

        poll.EndedAt.ShouldBe(endedAt);
    }

    [Test]
    public void Apply_PollEnded_WithDifferentId_DoesNotSetEndedAt()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);

        PollEnded ended = new(PollId.New(), DateTimeOffset.UtcNow);

        poll.Apply(ended);

        poll.EndedAt.ShouldBeNull();
    }

    [Test]
    public void Apply_PollEnded_WhenNull_DoesNotThrow()
    {
        Poll poll = Poll.Create("initial");

        Action act = () => poll.Apply((PollEnded)null!);

        act.ShouldNotThrow();
    }

    // ── Apply(PollAnswersAdded) ───────────────────────────────────────────

    [Test]
    public void Apply_PollAnswersAdded_ReplacesExistingAnswers()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);

        string[] firstBatch = [_faker.Lorem.Word(), _faker.Lorem.Word()];
        poll.Apply(new PollAnswersAdded(created.Id, firstBatch));

        string[] secondBatch = [_faker.Lorem.Word(), _faker.Lorem.Word(), _faker.Lorem.Word()];
        poll.Apply(new PollAnswersAdded(created.Id, secondBatch));

        poll.Answers.Count.ShouldBe(3);
    }

    [Test]
    public void Apply_PollAnswersAdded_IgnoresBlankAnswers()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);

        string[] answers = [_faker.Lorem.Word(), "  ", string.Empty, _faker.Lorem.Word()];
        poll.Apply(new PollAnswersAdded(created.Id, answers));

        poll.Answers.Count.ShouldBe(2);
    }

    [Test]
    public void Apply_PollAnswersAdded_WhenNull_DoesNotThrow()
    {
        Poll poll = Poll.Create("initial");

        Action act = () => poll.Apply((PollAnswersAdded)null!);

        act.ShouldNotThrow();
    }

    // ── Apply(PollUpdated) ────────────────────────────────────────────────

    [Test]
    public void Apply_PollUpdated_UpdatesNameAndQuestion()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);

        string newName = _faker.Lorem.Sentence(3);
        string newQuestion = _faker.Lorem.Sentence(8);
        PollUpdated updated = new(created.Id, newName, newQuestion, DateTimeOffset.UtcNow);

        poll.Apply(updated);

        poll.Name.ShouldBe(newName);
        poll.Question.ShouldBe(newQuestion);
    }

    [Test]
    public void Apply_PollUpdated_WhenDeleted_DoesNotUpdate()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);
        poll.Apply(new PollDeleted(created.Id, DateTimeOffset.UtcNow));

        string originalName = poll.Name;
        PollUpdated updated = new(created.Id, _faker.Lorem.Sentence(3), _faker.Lorem.Sentence(8), DateTimeOffset.UtcNow);

        poll.Apply(updated);

        poll.Name.ShouldBe(originalName);
    }

    [Test]
    public void Apply_PollUpdated_WhenNull_DoesNotThrow()
    {
        Poll poll = Poll.Create("initial");

        Action act = () => poll.Apply((PollUpdated)null!);

        act.ShouldNotThrow();
    }

    // ── Apply(PollDeleted) ────────────────────────────────────────────────

    [Test]
    public void Apply_PollDeleted_SetsIsDeletedAndDeletedAt()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);

        DateTimeOffset deletedAt = DateTimeOffset.UtcNow;
        poll.Apply(new PollDeleted(created.Id, deletedAt));

        poll.IsDeleted.ShouldBeTrue();
        poll.DeletedAt.ShouldBe(deletedAt);
    }

    [Test]
    public void Apply_PollDeleted_WithDifferentId_DoesNotMarkDeleted()
    {
        PollCreated created = PollFakers.BuildPollCreated();
        Poll poll = Poll.Create("initial");
        poll.Apply(created);

        poll.Apply(new PollDeleted(PollId.New(), DateTimeOffset.UtcNow));

        poll.IsDeleted.ShouldBeFalse();
    }

    [Test]
    public void Apply_PollDeleted_WhenNull_DoesNotThrow()
    {
        Poll poll = Poll.Create("initial");

        Action act = () => poll.Apply((PollDeleted)null!);

        act.ShouldNotThrow();
    }
}
