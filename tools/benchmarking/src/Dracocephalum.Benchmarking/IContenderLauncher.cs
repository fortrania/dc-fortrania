namespace Dracocephalum.Benchmarking;

/// <summary>Starts contenders. What a run is given, so that a test gives it contenders that are no programs.</summary>
internal interface IContenderLauncher
{
    /// <summary>Starts a contender and waits for it to say it is ready.</summary>
    /// <param name="name">The contender's name.</param>
    /// <param name="contender">What it is run with.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The session, which the caller disposes of.</returns>
    /// <exception cref="BenchmarkException">It could not be started, or did not say it was ready.</exception>
    Task<IContenderSession> StartAsync(string name, SuiteOptions.ContenderOptions contender, CancellationToken cancellationToken);
}
