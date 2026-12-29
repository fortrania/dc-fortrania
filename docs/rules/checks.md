# Checks on demand

Applies when adding, naming or starting a check that is not part of the
build. It amends the toolkit's
[`agentics/rules/delivery/checks-on-demand.md`](../../agentics/rules/delivery/checks-on-demand.md)
in one thing, and everything else there stands: there a project of trials
is built and tested with the rest and is no check on demand; here it is
one too.

## `trials` is a kind here

| Word | What it answers |
|---|---|
| `trials` | how a candidate stands to its baseline, as a ratio taken in pairs in one process, on a machine nobody working here has |

- **Why it is one here.** Performance is this repository's first design
  constraint, [`performance.md`](performance.md), and a change made for
  speed is decided by a trial. A developer's machine is one processor,
  and its figures stay on it; a hosted runner is another make of
  processor or another architecture, and what it measured may be
  written down.
- **It answers a ratio and never a time.** A hosted runner is shared, and
  its speed changes from one minute to the next. A pair meets the same
  machine; two runs do not, and neither does a time in nanoseconds.
- **The word is in its three places**, as the toolkit's rule has it:
  `tools/trials`, `.github/workflows/trials.yml`, and the pipeline
  `Trials`.
- **It is asked `only`, `rounds` and `runner`.** `only` is patterns over
  `Class.Method`, in the tool's own words, and all the trials where it is
  empty. `rounds` is how many times the tool is run, each in a process of
  its own, since where the compiled code lies moves a figure: one that
  holds over the rounds is one to take. It has no `suite` and no
  `sample`: the trials are the repository's own, and few.
- **The project is still built and tested with the rest.** The tests say
  that a candidate gives what its baseline gives; the pipeline says what
  it costs.
