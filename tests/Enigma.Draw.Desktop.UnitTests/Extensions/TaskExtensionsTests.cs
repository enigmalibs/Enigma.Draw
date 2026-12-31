using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Draw.Desktop.Extensions;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Extensions;

public sealed class TaskExtensionsTests
{
    private readonly FakeErrorReporter _reporter = new();

    [Fact]
    public void WorkThatSucceededOrWasCancelled_SaysNothing()
    {
        Task.CompletedTask.Forget(_reporter);
        Task.FromCanceled(new CancellationToken(canceled: true)).Forget(_reporter);

        Assert.Empty(_reporter.Reports);
    }

    [Fact]
    public void WorkThatAlreadyFailed_IsReported()
    {
        InvalidOperationException failure = new("x");

        Task.FromException(failure).Forget(_reporter);

        Assert.Equal((failure, "background"), Assert.Single(_reporter.Reports));
    }

    [Fact]
    public void WorkThatFailsLater_IsReportedThen()
    {
        TaskCompletionSource work = new();
        InvalidOperationException failure = new("x");

        work.Task.Forget(_reporter);
        Assert.Empty(_reporter.Reports);

        // The report is made by the thread that ends the work.
        work.SetException(failure);
        Assert.Same(failure, Assert.Single(_reporter.Reports).Exception);
    }

    [Fact]
    public void EachFailureOfWorkDoneTogether_IsReported()
    {
        Exception[] failures = [new InvalidOperationException("a"), new TimeoutException("b")];

        Task.WhenAll(failures.Select(Task.FromException)).Forget(_reporter);

        Assert.Equal(failures, _reporter.Reports.Select(report => report.Exception));
    }
}
