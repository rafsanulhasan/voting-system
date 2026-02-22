extern alias WebAlias;

using Bunit;

using System.Net.Http.Json;

using PollManagementPage = WebAlias::VotingSystem.Web.Components.Pages.PollManagement;

namespace VotingSystem.Tests.Polls.UI;

/// <summary>
/// bUnit tests for the <c>PollManagement</c> page component.
/// Each test creates its own <see cref="BunitContext"/> so services are always
/// registered before the service provider is built (before any first render).
/// </summary>
[TestFixture]
internal sealed class PollManagementComponentTests
{
    private Faker _faker = new();

    [SetUp]
    public void SetUp() => _faker = new();

    // ─── Context factory ─────────────────────────────────────────────────

    private static BunitContext CreateContext(HttpResponseMessage response)
    {
        BunitContext ctx = new();
        FakeHttpClientHandler handler = new(response);
        HttpClient client = new(handler) { BaseAddress = new Uri("http://localhost/") };
        ctx.Services.AddSingleton<IHttpClientFactory>(new FakeHttpClientFactory(client));
        return ctx;
    }

    private static BunitContext CreateContext(Exception exception)
    {
        BunitContext ctx = new();
        ThrowingHttpClientHandler handler = new(exception);
        HttpClient client = new(handler) { BaseAddress = new Uri("http://localhost/") };
        ctx.Services.AddSingleton<IHttpClientFactory>(new FakeHttpClientFactory(client));
        return ctx;
    }

    // ─── Tests ───────────────────────────────────────────────────────────

    [Test]
    public void PollManagement_OnLoad_RendersCreatePollForm()
    {
        HttpResponseMessage emptyResponse = new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(Array.Empty<object>())
        };
        using BunitContext ctx = CreateContext(emptyResponse);

        IRenderedComponent<PollManagementPage> component = ctx.Render<PollManagementPage>();

        component.Find("#create-name").ShouldNotBeNull();
        component.Find("#create-question").ShouldNotBeNull();
    }

    [Test]
    public void PollManagement_WhenNoPollsExist_ShowsNoPollsFoundMessage()
    {
        HttpResponseMessage emptyResponse = new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(Array.Empty<object>())
        };
        using BunitContext ctx = CreateContext(emptyResponse);

        IRenderedComponent<PollManagementPage> component = ctx.Render<PollManagementPage>();

        component.Markup.ShouldContain("No polls found.");
    }

    [Test]
    public void PollManagement_WhenPollsExist_RendersPollNamesInList()
    {
        string pollName1 = _faker.Lorem.Sentence(2);
        string pollName2 = _faker.Lorem.Sentence(2);

        object[] pollData =
        [
            new { Id = Guid.CreateVersion7(), Name = pollName1 },
            new { Id = Guid.CreateVersion7(), Name = pollName2 }
        ];

        HttpResponseMessage response = new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(pollData)
        };
        using BunitContext ctx = CreateContext(response);

        IRenderedComponent<PollManagementPage> component = ctx.Render<PollManagementPage>();

        component.Markup.ShouldContain(pollName1);
        component.Markup.ShouldContain(pollName2);
    }

    [Test]
    public void PollManagement_WhenHttpFails_ShowsErrorAlert()
    {
        HttpRequestException exception = new("Network error");
        using BunitContext ctx = CreateContext(exception);

        IRenderedComponent<PollManagementPage> component = ctx.Render<PollManagementPage>();

        component.Markup.ShouldContain("alert");
        component.Markup.ShouldContain("Failed to load polls");
    }

    [Test]
    public void PollManagement_ContainsDeleteForm()
    {
        HttpResponseMessage emptyResponse = new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(Array.Empty<object>())
        };
        using BunitContext ctx = CreateContext(emptyResponse);

        IRenderedComponent<PollManagementPage> component = ctx.Render<PollManagementPage>();

        component.Find("#delete-id").ShouldNotBeNull();
    }

    [Test]
    public void PollManagement_ContainsUpdateForm()
    {
        HttpResponseMessage emptyResponse = new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(Array.Empty<object>())
        };
        using BunitContext ctx = CreateContext(emptyResponse);

        IRenderedComponent<PollManagementPage> component = ctx.Render<PollManagementPage>();

        component.Find("#update-id").ShouldNotBeNull();
        component.Find("#update-name").ShouldNotBeNull();
        component.Find("#update-question").ShouldNotBeNull();
    }

    // ─── Inner stubs ──────────────────────────────────────────────────────

    private sealed class FakeHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class FakeHttpClientHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => Task.FromResult(response);
    }

    private sealed class ThrowingHttpClientHandler(Exception exception) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => Task.FromException<HttpResponseMessage>(exception);
    }
}
