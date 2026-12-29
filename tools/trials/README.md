# trials

Tries ways of writing one thing against each other, in the Fortrania
runtime and in the forms the translator could emit, so that a change
made for speed comes with its figures. It is no standing comparison
with other compilers or libraries: each trial is a question of design,
kept where the way it was answered is worth reading or running again.

| | |
|---|---|
| Category | `tools/` |
| Kind | tool |
| Solution | `Fortrania.Trials.slnx` |
| Projects | `src/Fortrania.Trials`, `test/Fortrania.Trials.Tests` |

## What it does

Each trial is a class that sets what is done today, as the baseline,
against other ways of doing the same. A candidate that proves faster
moves into the runtime or the emitter, and the design, in
[`docs/design`](../../docs/design), keeps the answer where it shaped the
code.

**A trial stays where both hold**: how the question was answered is worth
reading, and words alone would tell it badly, as where several forms
are written by hand or the outcome turns on how the trial is set up. A
trial whose answer a sentence carries is taken out once the design has
the sentence and its figure.

A class is written once, with BenchmarkDotNet's attributes, and measured
in either of two ways:

- **In pairs**, by a runner of this tool's own, which says how a candidate
  stands to its baseline as a ratio. This is the one to decide by.
- **By BenchmarkDotNet**, for a time in nanoseconds and what a call
  allocates, on a machine whose speed is steady.

It refers to the runtime as a project, so what is measured is the runtime
as it is in the tree.

## Run it

    dotnet build Fortrania.Trials.slnx --nologo -v:q
    dotnet test  Fortrania.Trials.slnx

From this folder, always in `Release`:

    dotnet run -c Release --project src/Fortrania.Trials
    dotnet run -c Release --project src/Fortrania.Trials -- '*'
    dotnet run -c Release --project src/Fortrania.Trials -- 'StackEntry*.Choose*'
    dotnet run -c Release --project src/Fortrania.Trials -- --absolute --filter '*StackEntry*'

With no argument it lists the benchmarks and runs none. Patterns over
`Class.Method`, `*` for anything, measure in pairs the candidates they
match, each against its baseline; a comparison takes about half a second.
`--absolute` hands what follows it to BenchmarkDotNet, some twenty-five
seconds a benchmark.

It is no part of `dotnet test`, and no change starts it.

### On a hosted machine

The pipeline `Trials`, `.github/workflows/trials.yml`, runs the tool on a
runner of the host, started by hand:

    gh workflow run trials.yml --ref <branch> -f only='HostFile*' -f runner=ubuntu-24.04

| Input | Says | Left empty |
|---|---|---|
| `only` | patterns over `Class.Method`, parted by blanks | every trial |
| `rounds` | how many times the tool is run, each in a process of its own | 3 |
| `runner` | the machine | never empty |

The run's page has the processor, the commit and a table for each round.
A shared runner's times mean nothing, and its ratios do: a pair meets the
same machine. A figure is taken where the rounds agree on it.
[`docs/rules/checks.md`](../../docs/rules/checks.md) has the rule.

## Reading the figures

The paired run prints a row for each candidate:

| Column | Says |
|---|---|
| Ratio | the candidate's time over the baseline's, the median of 300 pairs; below one is faster |
| Middle half | the range half of the pairs' ratios fell in, which is how far the pairs disagree |
| the last | `faster` or `slower` when that range lies wholly to one side of one, `same` otherwise |
| Baseline ns, Candidate ns | the least time an operation took; to be read as a size and not compared |

**Why pairs.** A machine's speed is not constant, a virtual one's least of
all. On the machine this was written on, a loop that touches no memory took
anything from 60 to 166 milliseconds from one run of it to the next, and
the same benchmark under BenchmarkDotNet gave 8 ns or 20 ns. A pair is two
slices half a millisecond long, one of each, which meet the same machine;
the ratios of three runs then agreed to the second decimal while the
times moved by a factor of three.

**A control tells a real difference from one of placement.** Where a
candidate lies in this assembly and the baseline in the runtime's, a copy
of the baseline placed and called as the candidate is shows what that
alone is worth. A first candidate here looked up to four times faster
before it had one, and was level or slower with it.

**A difference under a fifth, in a method of a few nanoseconds, is not yet
a finding.** A pair removes what the machine does and not where the
compiled code lies, which is decided by what else was compiled before it.
One comparison here read 0.91 in one set of benchmarks and 1.08 in
another, each to a percent, run after run. Take a direction that holds
when the benchmark is run alone, with the others, and with its baseline
and candidate exchanged; `TODO.md` at the root has the entry for doing
that in the tool.

## Configuration

None.

## Notes

What the figures depend on, each with its reason beside the code:

- **Every method is compiled once, fully optimized**, in the project file.
  Left to the runtime, a method is compiled again in the background a while
  after it is first called, and in a run this short that falls in the
  middle of a measurement. The figures are therefore without the
  optimizations a long-running program earns from its own profile;
  `TODO.md` at the root has the entry.
- **A benchmark method does its operation 64 times**, `TrialConfig.Repeats`,
  so that calling the method is no part of the figure worth taking away.
- **Code built without optimization stops the run**, in both ways of
  measuring. The solution holds the runtime's project for that reason:
  built from a solution that leaves it out, the runtime is built for
  debugging whatever configuration was asked for.
- **BenchmarkDotNet runs inside the tool's own process**, `TrialConfig`.
  Its usual way builds a project for each benchmark, which is most of what
  a run then waits for.
- **Where two values lie in memory changes what a copy between them
  costs.** A benchmark that copies keeps its values a fixed distance apart
  in one allocation, or measures the allocator's mood.
