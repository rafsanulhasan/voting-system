using System.Text;
using System.Text.Json;

using Microsoft.Extensions.Caching.Distributed;

using NSubstitute;

using VotingSystem.Modules.Poll;
using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Tests.Polls.Unit;

/// <summary>
/// Unit tests for <see cref="CachedPollService"/>.
/// All external dependencies are substituted via NSubstitute so tests run
/// without any infrastructure (no postgres, no redis).
/// </summary>
[TestFixture]
internal sealed class CachedPollServiceTests
{
    private IPollService _inner = null!;
    private IDistributedCache _cache = null!;
    private CachedPollService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _inner = Substitute.For<IPollService>();
        _cache = Substitute.For<IDistributedCache>();
        _sut = new(_inner, _cache);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private static byte[] Utf8(string s) => Encoding.UTF8.GetBytes(s);

    private static async IAsyncEnumerable<string> StringsAsync(IEnumerable<string> items)
    {
        foreach (string item in items) { yield return item; }
        await Task.CompletedTask;
    }

    private static async IAsyncEnumerable<PollAnswer> AnswersAsync(IEnumerable<PollAnswer> items)
    {
        foreach (PollAnswer item in items) { yield return item; }
        await Task.CompletedTask;
    }

    // ── GetAllPolls ───────────────────────────────────────────────────────

    [Test]
    public async Task GetAllPolls_WhenCacheReturnsNull_ReturnsEmpty_AndDoesNotCallInner()
    {
        // GetStringAsync is an extension over IDistributedCache.GetAsync — mock the real interface method.
        _cache.GetAsync("all_polls", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<byte[]?>(null));

        List<string> result = await _sut.GetAllPolls(CancellationToken.None).ToListAsync();

        result.ShouldBeEmpty();
        _inner.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task GetAllPolls_WhenCacheReturnsWhitespace_ReturnsEmpty_AndDoesNotCallInner()
    {
        _cache.GetAsync("all_polls", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<byte[]?>(Utf8("   ")));

        List<string> result = await _sut.GetAllPolls(CancellationToken.None).ToListAsync();

        result.ShouldBeEmpty();
        _inner.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task GetAllPolls_WhenCacheReturnsEmptyArray_DelegatesToInnerService()
    {
        _cache.GetAsync("all_polls", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<byte[]?>(Utf8("[]")));

        _inner.GetAllPolls(Arg.Any<CancellationToken>())
              .Returns(StringsAsync(["Alpha", "Beta"]));

        List<string> result = await _sut.GetAllPolls(CancellationToken.None).ToListAsync();

        result.ShouldBe(["Alpha", "Beta"]);
        _inner.Received(1).GetAllPolls(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetAllPolls_WhenCacheReturnsNullJson_ReturnsEmpty_AndDoesNotCallInner()
    {
        // JSON "null" deserializes to a null List<Poll> — service returns empty.
        _cache.GetAsync("all_polls", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<byte[]?>(Utf8("null")));

        List<string> result = await _sut.GetAllPolls(CancellationToken.None).ToListAsync();

        result.ShouldBeEmpty();
        _inner.ReceivedCalls().ShouldBeEmpty();
    }

    // ── GetPollAnswers ────────────────────────────────────────────────────

    [Test]
    public async Task GetPollAnswers_WhenCacheReturnsNull_ReturnsEmpty_AndDoesNotCallInner()
    {
        PollId pollId = PollId.New();
        _cache.GetAsync($"poll_{pollId}", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<byte[]?>(null));

        List<PollAnswer> result = await _sut.GetPollAnswers(pollId, CancellationToken.None).ToListAsync();

        result.ShouldBeEmpty();
        _inner.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task GetPollAnswers_WhenCacheReturnsWhitespace_ReturnsEmpty_AndDoesNotCallInner()
    {
        PollId pollId = PollId.New();
        _cache.GetAsync($"poll_{pollId}", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<byte[]?>(Utf8("   ")));

        List<PollAnswer> result = await _sut.GetPollAnswers(pollId, CancellationToken.None).ToListAsync();

        result.ShouldBeEmpty();
        _inner.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task GetPollAnswers_WhenCacheReturnsEmptyArray_DelegatesToInnerService()
    {
        PollId pollId = PollId.New();
        _cache.GetAsync($"poll_{pollId}", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<byte[]?>(Utf8("[]")));

        PollAnswer expected = new() { Answer = "Yes", VoteCount = 3 };
        _inner.GetPollAnswers(pollId, Arg.Any<CancellationToken>())
              .Returns(AnswersAsync([expected]));

        List<PollAnswer> result = await _sut.GetPollAnswers(pollId, CancellationToken.None).ToListAsync();

        result.Count.ShouldBe(1);
        result[0].Answer.ShouldBe("Yes");
        result[0].VoteCount.ShouldBe(3);
        _inner.Received(1).GetPollAnswers(pollId, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetPollAnswers_WhenCacheHasAnswers_ReturnsCachedAnswers_WithoutCallingInner()
    {
        PollId pollId = PollId.New();

        // PollAnswer has all public setters so System.Text.Json can deserialize it directly.
        // Omit Id / PollId fields — they will default; we only assert on Answer and VoteCount.
        string json = JsonSerializer.Serialize(new[]
        {
            new { Answer = "Option A", VoteCount = 10 },
            new { Answer = "Option B", VoteCount = 5 },
        });
        _cache.GetAsync($"poll_{pollId}", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<byte[]?>(Utf8(json)));

        List<PollAnswer> result = await _sut.GetPollAnswers(pollId, CancellationToken.None).ToListAsync();

        result.Count.ShouldBe(2);
        result[0].Answer.ShouldBe("Option A");
        result[0].VoteCount.ShouldBe(10);
        result[1].Answer.ShouldBe("Option B");
        result[1].VoteCount.ShouldBe(5);
        _inner.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task GetPollAnswers_WhenCacheReturnsNullJson_ReturnsEmpty_AndDoesNotCallInner()
    {
        PollId pollId = PollId.New();
        _cache.GetAsync($"poll_{pollId}", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<byte[]?>(Utf8("null")));

        List<PollAnswer> result = await _sut.GetPollAnswers(pollId, CancellationToken.None).ToListAsync();

        result.ShouldBeEmpty();
        _inner.ReceivedCalls().ShouldBeEmpty();
    }
}
