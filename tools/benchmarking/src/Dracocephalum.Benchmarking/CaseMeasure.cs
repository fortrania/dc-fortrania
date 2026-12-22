namespace Dracocephalum.Benchmarking;

/// <summary>What is asked of every contender for a case.</summary>
internal enum CaseMeasure
{
    /// <summary>How long the case takes, against the reference.</summary>
    Time,

    /// <summary>How near its result comes to the referee's, which has it exactly.</summary>
    Nearness,
}
