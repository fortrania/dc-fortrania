namespace Dracocephalum.Benchmarking;

/// <summary>Starts contenders as the programs a suite's file names, each a shim spoken to by lines.</summary>
/// <param name="workingDirectory">The suite's folder, which a contender runs in.</param>
/// <param name="core">The processor every contender is kept to, or <see langword="null"/> for wherever the system puts each.</param>
/// <param name="caseTimeout">How long a contender may take over a case beyond what it is asked to repeat it for.</param>
/// <param name="timeProvider">The clock the limits are counted on.</param>
internal sealed class ProcessContenderLauncher(string workingDirectory, int? core, TimeSpan caseTimeout, TimeProvider timeProvider) : IContenderLauncher
{
    /// <inheritdoc/>
    public async Task<IContenderSession> StartAsync(string name, SuiteOptions.ContenderOptions contender, CancellationToken cancellationToken) =>
        await LineContenderSession.StartAsync(name, contender, workingDirectory, core, LineContenderSession.DefaultReadyTimeout, caseTimeout, timeProvider, cancellationToken).ConfigureAwait(false);
}
