using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.Extensions;

/// <summary>
/// Work started and not awaited.
/// </summary>
public static class TaskExtensions
{
    extension(Task task)
    {
        /// <summary>
        /// Lets the work run on without anyone awaiting it, and hands a failure to
        /// <paramref name="reporter"/> instead of letting it vanish in a task nobody looks at.
        /// </summary>
        /// <param name="reporter">Where a failure is reported, as coming from <c>background</c>.</param>
        /// <remarks>
        /// A cancelled task is no failure and says nothing; a failure is reported once per inner
        /// exception, from whatever thread the task ends on.
        /// </remarks>
        public void Forget(IErrorReporter reporter)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(reporter);

            if (task.IsCompleted)
            {
                Observe(task, reporter);
                return;
            }

            // The continuation's own task is discarded on purpose: Observe does not throw for a
            // well-behaved reporter, so it never faults.
            _ = task.ContinueWith(
                (completed, state) => Observe(completed, (IErrorReporter)state!),
                reporter,
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }

    private static void Observe(Task task, IErrorReporter reporter)
    {
        if (task is not { IsFaulted: true, Exception: { } failure })
        {
            return;
        }

        foreach (Exception exception in failure.InnerExceptions)
        {
            reporter.Report(exception, "background");
        }
    }
}
