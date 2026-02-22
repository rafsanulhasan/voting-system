using System.Reflection;

using NetArchTest.Rules;

using VotingSystem.Modules.Poll.Domain;

namespace VotingSystem.Tests.Polls.Architecture;

/// <summary>
/// Slice-specific architecture tests for the Poll bounded context.
/// Verifies Clean Architecture dependency rules hold within the Poll vertical slice.
/// </summary>
[TestFixture]
internal sealed class PollsDependencyTests
{
    private static readonly Assembly _pollAssembly = typeof(Poll).Assembly;

    [Test]
    public void PollDomain_ShouldNotReference_ApplicationLayer()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Domain")
            .ShouldNot()
            .HaveDependencyOn("VotingSystem.Modules.Poll.Application")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Poll Domain must not depend on Poll Application: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void PollDomain_ShouldNotReference_InfrastructureLayer()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Domain")
            .ShouldNot()
            .HaveDependencyOn("VotingSystem.Modules.Poll.Infrastructure")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Poll Domain must not depend on Poll Infrastructure: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void PollDomain_ShouldNotReference_PresentationLayer()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Domain")
            .ShouldNot()
            .HaveDependencyOn("VotingSystem.Modules.Poll.Presentation")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Poll Domain must not depend on Poll Presentation: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void PollInfrastructure_ShouldNotReference_PresentationLayer()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ResideInNamespace("VotingSystem.Modules.Poll.Infrastructure")
            .ShouldNot()
            .HaveDependencyOn("VotingSystem.Modules.Poll.Presentation")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"Poll Infrastructure must not depend on Poll Presentation: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void PollMessages_ShouldResideInDomainNamespace()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ImplementInterface(typeof(IMessage))
            .Should()
            .ResideInNamespace("VotingSystem.Modules.Poll.Domain")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"All Poll messages must reside in Domain namespace: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Test]
    public void PollCommands_ShouldResideInDomainNamespace()
    {
        TestResult result = Types.InAssembly(_pollAssembly)
            .That()
            .ImplementInterface(typeof(ICommand))
            .Should()
            .ResideInNamespace("VotingSystem.Modules.Poll.Domain")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"All Poll commands must reside in Domain namespace: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
