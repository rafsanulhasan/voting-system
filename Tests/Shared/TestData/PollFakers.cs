using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Tests.Shared.TestData;

/// <summary>
/// Centralized Bogus Faker definitions for Poll-related domain types.
/// All test classes should consume these instead of creating ad-hoc data.
/// </summary>
internal static class PollFakers
{
    public static readonly Faker<CreatePoll> CreatePollFaker = new Faker<CreatePoll>()
        .CustomInstantiator(f => new CreatePoll(
            Name: f.Lorem.Sentence(3),
            Question: f.Lorem.Sentence(8)
        ));

    public static readonly Faker<CreatePollMessage> CreatePollMessageFaker = new Faker<CreatePollMessage>()
        .CustomInstantiator(f => new CreatePollMessage(
            Id: PollId.New(),
            Name: f.Lorem.Sentence(3),
            Question: f.Lorem.Sentence(8),
            CreatedAt: f.Date.RecentOffset()
        ));

    public static readonly Faker<UpdatePollMessage> UpdatePollMessageFaker = new Faker<UpdatePollMessage>()
        .CustomInstantiator(f => new UpdatePollMessage(
            Id: PollId.New(),
            Name: f.Lorem.Sentence(3),
            Question: f.Lorem.Sentence(8),
            UpdatedAt: f.Date.RecentOffset()
        ));

    public static readonly Faker<DeletePollMessage> DeletePollMessageFaker = new Faker<DeletePollMessage>()
        .CustomInstantiator(f => new DeletePollMessage(
            Id: PollId.New(),
            DeletedAt: f.Date.RecentOffset()
        ));

    public static readonly Faker<PollCreated> PollCreatedFaker = new Faker<PollCreated>()
        .CustomInstantiator(f => new PollCreated(
            Id: PollId.New(),
            Name: f.Lorem.Sentence(3),
            Question: f.Lorem.Sentence(8),
            CreatedAt: f.Date.RecentOffset()
        ));

    public static readonly Faker<PollUpdated> PollUpdatedFaker = new Faker<PollUpdated>()
        .CustomInstantiator(f => new PollUpdated(
            Id: PollId.New(),
            Name: f.Lorem.Sentence(3),
            Question: f.Lorem.Sentence(8),
            UpdatedAt: f.Date.RecentOffset()
        ));

    public static readonly Faker<PollDeleted> PollDeletedFaker = new Faker<PollDeleted>()
        .CustomInstantiator(f => new PollDeleted(
            Id: PollId.New(),
            DeletedAt: f.Date.RecentOffset()
        ));

    public static PollCreated BuildPollCreated(PollId? id = null)
    {
        PollCreated faked = PollCreatedFaker.Generate();
        return id is null ? faked : faked with { Id = id.Value };
    }
}
