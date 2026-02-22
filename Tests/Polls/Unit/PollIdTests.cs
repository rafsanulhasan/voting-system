using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Tests.Polls.Unit;

/// <summary>
/// Unit tests for PollId value object.
/// Validates factory, parsing, implicit conversion, and guard clauses.
/// </summary>
[TestFixture]
internal sealed class PollIdTests
{
    [Test]
    public void New_Parameterless_CreatesGuidV7()
    {
        PollId id = PollId.New();

        ((Guid)id).ShouldNotBe(Guid.Empty);
        ((Guid)id).Version.ShouldBe(7);
    }

    [Test]
    public void TryParse_WithValidGuidV7_ReturnsSome()
    {
        Guid guidV7 = Guid.CreateVersion7();

        LanguageExt.Common.OptionalResult<PollId> result = PollId.TryParse(guidV7);

        result.IsSome.ShouldBeTrue();
    }

    [Test]
    public void TryParse_WithEmptyGuid_ReturnsNone()
    {
        LanguageExt.Common.OptionalResult<PollId> result = PollId.TryParse(Guid.Empty);

        result.IsNone.ShouldBeTrue();
    }

    [Test]
    public void TryParse_WithNull_ReturnsFaulted()
    {
        LanguageExt.Common.OptionalResult<PollId> result = PollId.TryParse((Guid?)null);

        result.IsFaulted.ShouldBeTrue();
    }

    [Test]
    public void TryParse_WithGuidV4_ReturnsFaulted()
    {
        // Guid.NewGuid() produces V4
#pragma warning disable CA5394
        Guid guidV4 = Guid.NewGuid();
#pragma warning restore CA5394

        LanguageExt.Common.OptionalResult<PollId> result = PollId.TryParse(guidV4);

        result.IsFaulted.ShouldBeTrue();
    }

    [Test]
    public void TryParse_WithValidString_ReturnsSomePollId()
    {
        string guidString = Guid.CreateVersion7().ToString();

        LanguageExt.Common.OptionalResult<PollId> result = PollId.TryParse(guidString);

        result.IsSome.ShouldBeTrue();
    }

    [Test]
    public void TryParse_WithInvalidString_ReturnsFaulted()
    {
        LanguageExt.Common.OptionalResult<PollId> result = PollId.TryParse("not-a-guid");

        result.IsFaulted.ShouldBeTrue();
    }

    [Test]
    public void ImplicitConversion_ToGuid_ReturnsUnderlyingValue()
    {
        PollId id = PollId.New();
        Guid guid = id;

        guid.ShouldNotBe(Guid.Empty);
        guid.Version.ShouldBe(7);
    }

    [Test]
    public void Empty_IsEmptyGuid()
    {
        ((Guid)PollId.Empty).ShouldBe(Guid.Empty);
    }
}
