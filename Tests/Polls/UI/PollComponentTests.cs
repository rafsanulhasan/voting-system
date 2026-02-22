extern alias WebAlias;

using AngleSharp.Dom;

using Bunit;

using PollPage = WebAlias::VotingSystem.Web.Components.Pages.Poll;

namespace VotingSystem.Tests.Polls.UI;

/// <summary>
/// bUnit tests for the <c>Poll</c> page component.
/// Verifies that the route parameter is rendered correctly.
/// </summary>
[TestFixture]
internal sealed class PollComponentTests : BunitTestBase
{
    [Test]
    public void Poll_RendersSelectedPollIdInMarkup()
    {
        Guid pollId = Guid.CreateVersion7();

        IRenderedComponent<PollPage> component =
            Context.Render<PollPage>(
                parameters => parameters.Add(p => p.Id, pollId));

        component.Find("strong").TextContent.ShouldBe(pollId.ToString());
    }

    [Test]
    public void Poll_ContainsBackLinkToManagement()
    {
        IRenderedComponent<PollPage> component =
            Context.Render<PollPage>(
                parameters => parameters.Add(p => p.Id, Guid.CreateVersion7()));

        IElement link = component.Find("a");

        link.GetAttribute("href").ShouldBe("/polls/manage");
    }

    [Test]
    public void Poll_PageTitle_ContainsPoll()
    {
        IRenderedComponent<PollPage> component =
            Context.Render<PollPage>(
                parameters => parameters.Add(p => p.Id, Guid.CreateVersion7()));

        component.Markup.ShouldContain("Poll");
    }
}

