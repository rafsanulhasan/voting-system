using Bunit;

namespace VotingSystem.Tests.Polls.UI;

/// <summary>
/// bUnit Blazor component test base — provides <see cref="BunitContext"/> lifecycle
/// integration with NUnit so each test gets a clean component rendering context.
/// </summary>
internal abstract class BunitTestBase : IDisposable
{
    private BunitContext? _context;

    protected BunitContext Context => _context ??= new BunitContext();

    [TearDown]
    public void BunitTearDown()
    {
        _context?.Dispose();
        _context = null;
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _context?.Dispose();
            _context = null;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
