# benchmarking

Sets programs against each other, in turn, and says how each stands to
one of them: whatever they are written in.

| | |
|---|---|
| Category | `tools/` |
| Kind | tool |
| Solution | `Dracocephalum.Benchmarking.slnx` |
| Projects | `src/Dracocephalum.Benchmarking`, `test/Dracocephalum.Benchmarking.Tests`, `suites/matmul/shims/kernel`, `suites/matmul/shims/referee` |

## What it does

A **suite** is one subject, a folder under [`suites`](suites): its
`suite.json` names the **contenders**, each a small program, a **shim**,
that takes cases and gives their times; the folder `sets` holds the
**cases** as data; and a **preset** says how a run is taken. The driver
knows nothing of what a case is. It builds and starts each shim, has
every one take each case once a round, in an order drawn afresh and on
one processor, and gives each contender's time over the reference's,
round by round. [`docs/planned/benchmarks.md`](../../docs/planned/benchmarks.md)
has the design and what of it is still to build.

It is named for no product of this repository, as it is none's: it goes
with the kernel to the kernel's own repository. It stands beside
[`benchmarks`](../benchmarks/README.md), which sets ways of writing one
thing against each other inside one process of the platform.

## Run it

    dotnet build Dracocephalum.Benchmarking.slnx --nologo -v:q
    dotnet test  Dracocephalum.Benchmarking.slnx

From this folder, in `Release`:

    dotnet run -c Release --project src/Dracocephalum.Benchmarking -- run suites/matmul/suite.json

That takes the suite's own preset, `quick`: a dozen cases in a few
seconds. Whatever the command line does not say is the suite's file's
and the preset's, and everything may be said:

    ... run suites/matmul/suite.json --preset full
    ... run suites/matmul/suite.json --sets ladder --cases double/ --rounds 3
    ... run suites/matmul/suite.json --contenders gfortran-O0 --minimum-milliseconds 50
    ... run suites/matmul/suite.json --preset full --time-limit 300
    ... run suites/matmul/suite.json --preset accuracy
    ... run suites/matmul/suite.json --preset sections
    ... run suites/matmul/suite.json --sets ladder --reference gfortran-loops

`--help` lists the options. A run given a limit of time starts no
further case once it is used up, and what it has by then is written as
any run is; a contender that takes longer over one case than
`--case-timeout` allows, 300 seconds unless given, has failed the case.
A run is written to `results/`, which the
repository ignores: runs and the runs kept to compare against stay on
the machine. Its file is named for the suite, for what it took, the
sets where they were said and the preset where not, and for when.

**A contender takes no part in the cases its `leavesOut` names**, in the
suite's file: patterns, each a regular expression, of which a case
whose name any fits is not given to it.

    "leavesOut": [ "/single/", "/[0-9]x[0-9]x[0-9]$" ]

That is one precision, and the cubes of one figure a side. It is for
what a contender cannot take, or would take hours over. Such a case is
a dash in the run and no failure, and the run says at its start how
many cases of each set each contender is left out of.

## Holding a run against one that was kept

    dotnet run --project src/Dracocephalum.Benchmarking -- compare results/kept.json results/now.json

A run kept is any run's file, under whatever name it is given. The two
are to be of one suite and against one reference.

- **Times are never held against times.** A machine runs twice as fast
  one hour as another, so it is each contender's time over the
  reference's, within its own run, that the two runs are compared by.
- **A change is told where the rounds of the two lie apart**, every
  round of one below every round of the other or above, **and their
  middles differ by a tenth**, or by what `--beyond` says. Less than
  that is counted and not listed.
- **Whether each contender gave the bits it gave before is said
  whatever the times**: a change that was to change no bit is held to
  it.
- **A case every contender of which moved the same way is marked.**
  What they share is the reference, whose time is under each, so it may
  be the reference that changed.

`--contenders` and `--cases` choose what is looked at, as for a run.

    matmul: the later run's times over the earlier's, each a contender's time over that of gfortran ...
      earlier: preset libraries, ...; gfortran against itself 0.97 to 1.08
      later:   preset libraries, ...; gfortran against itself 0.91 to 1.22

    contender          cases  faster  slower  the middle change  other bits
    fortrania-normal      12       4       1               0.97           0
    openblas              12       1       1               0.98           0

    Faster by 0.1 and more, the two runs' rounds apart:
      fortrania-normal  quick/double/7x5x300       0.27 to   0.11    0.42
      openblas          quick/double/100x17x600    0.58 to   0.38    0.65 *

      * every contender of the case moved the same way: it may be gfortran's time that changed, ...

      Every contender gave the bits it gave before, in every case.

## What it needs

The reference compiler, `gfortran`, on the path, for the contenders of
the suite `matmul` that are built of
[`matmul.f90`](suites/matmul/shims/fortran/matmul.f90). A contender
whose compiler is not there fails to build, and the run says so.

**What a suite cannot say for every machine is a name in braces**, as
`{blis}` for where a library is: its value is the suite's local file's,
`suite.local.json` beside `suite.json`, or an environment variable's
of the name. The repository ignores the local file and keeps an
example of it,
[`suite.local.example.json`](suites/matmul/suite.local.example.json).
A contender that names what a machine has not is left out of a run
there, which says so, and nobody else is stopped by it:

    blis is left out: this machine has not blis.

## The contenders of `matmul`

| Contender | What it is |
|---|---|
| `gfortran` | `matmul.f90` by the reference compiler at `-O3 -march=native`, a product and its sum kept apart: the reference |
| `gfortran-O0` | the same without optimization |
| `gfortran-loops` | the same as the textbook's loops alone, in line at every size and one element at a time: slow, and of strict arithmetic's bits throughout |
| `fortrania-strict` | the runtime's kernel through a context, [`shims/kernel`](suites/matmul/shims/kernel/KernelShim.cs), in strict arithmetic |
| `fortrania-normal`, `-high`, `-higher`, `-highest` | the same in fused arithmetic, at each of its levels |
| `ifx` | `matmul.f90` by the second compiler, as it is told to be fast with every product and sum rounded as written; wants `{ifx}` |
| `mkl`, `blis`, `openblas` | a library's routine of the product each, on one thread: the same file with the product taken from [`gemm`](suites/matmul/shims/fortran/gemm/product_double.inc); want `{ifx}`, `{blis}` and `{openblas}` |
| `exact` | the referee, [`shims/referee`](suites/matmul/shims/referee/RefereeShim.cs): each sum worked out with nothing rounded, and rounded once |

The preset `quick` takes the first two of Fortrania's beside the
reference; `accuracy` and `full` take them all; `libraries` and
`libraries-sections` take the second compiler and the libraries.

Every contender built of Fortran is the one file, and the product in
it is three lines that are included: the language's `MATMUL` from the
folder [`matmul`](suites/matmul/shims/fortran/matmul/product_double.inc),
a library's routine from `gemm`, by which folder the build is given. A
library's routine is told of a block of a larger array by its leading
dimension, and of rows that lie apart not at all: those it is handed
as sections, which the compiler brings together before every call.

A clock steps by what its compiler gives it, a tenth of a microsecond
for one and a millisecond for another. The shim reads how far its own
steps and takes no batch of fewer than twenty steps, so a contender of
a coarse clock takes a tenth of a second and more over a case however
little is asked of it.

A case of `matmul` is three sizes, rows, columns and products summed,
as `3x4x5`; or six, as `3x4x5:2x-1x8`: then how far apart the rows of
the first matrix lie in the array it is a section of, and those of the
second in its own, backwards where below zero, and how many rows more
the first matrix's array has. Each shim makes the arrays and gives
`MATMUL`, or the kernel, the sections, as a program gives them. The
set `sections` has the same shapes in eight ways of lying, the whole
arrays among them: cases that stand in the same place of their lines
work on the same values, and what is of no section holds a value no
product of the data comes near, so that a contender that read it would
show in its bits.

The kernel's shim is written in C# and calls the kernel as translated
code does. `matmul.f90` as Fortrania translates it is to be a contender
beside it, which shows what the translation adds; the translator does
not take the file yet,
[`docs/planned/benchmarks.md`](../../docs/planned/benchmarks.md).

## Reading a run

    case                    gfortran, ns        gfortran-O0
    quick/double/3x3x3              57.8   6.34 [6.15-6.52]~

The reference's fastest time of the case, then each contender's time
over the reference's: the median of the rounds, and the least and the
most. `~` marks a result of other bits than the reference's, `!` data
that was not the reference's, `x` a failure. The last line is the
reference against itself, a second copy of it taken as any other
contender: a difference no larger than that says nothing.

## A quiet core

Every contender is kept to one logical processor, the third unless
`--core` says another, and the driver keeps itself off every processor
of that one's core, as the system says which those are: the other
thread of a core shares its caches. A run says what it did:

    Every contender on processor 2, whose core has 2 and 3; the driver kept off that core.

That is the run's own neighbour gone, and no more: whatever else the
system runs may still be put there, and on a virtual machine the host
decides what the core itself is shared with. So a round in which a
contender took half as long again as its median of the case, and more,
is set aside before the ratios are taken, and the run says how many
were:

    9 rounds of cases were set aside: a contender took 1.5 times its median of the case and more, ...

A neighbour on the core takes more from a contender that moves much
memory than from one that does not, so such a round's ratios are of
the machine and not of the contenders.

## Reading along a scan

After the table, a run that took scans says what they show:

    Along the scans: a contender's own time of a case over the mean of its times of the cases either side, ...
      ladder/double, scan 1, nx24x24
        fortrania-strict: 8x24x24 0.66; 9x24x24 1.35; other bits than gfortran's from 47x24x24
        gfortran: 11x24x24 1.47; 12x24x24 0.65

- **A time that stands out.** It is the contender's own time, the
  reference's as any other, set against its times of the cases before
  and after within one round and the median taken over the rounds;
  given where it is a quarter more or a fifth less. So what stands out
  is that contender's, and not the reference's showing through a
  ratio. Over a whole run a machine's speed moves by more than this
  looks for, which is why a contender's fastest times of two cases are
  not set side by side.
- **Where the bits change.** From which case a contender's result stops
  having the reference's bits, and from which it has them again: where
  either of the two changes the order or the rounding of its sums.

## Reading how near

A set whose file says `"measure": "nearness"` is not timed. Each
contender works each case out once and gives its values, which are set
against the referee's:

    case                      fortrania-highest     fortrania-normal             gfortran
    accuracy/double/8x8x3000           0 0 100%        71 4.63 27%          73 4.31 31%

For each contender: how far its farthest value is from the one
correctly rounded, how far its values are in the mean, both in steps of
the case's type from one value to the next, and how many of a hundred
are the very one. A count and `!` after them is of values that are no
number or infinite where the referee's is a number, or the other way.

## A shim

A shim says `ready` and the generators it has, then answers each line
that asks a case:

    ready lehmer
    case 1 double uniform lehmer 7 5000000 3 3 4 5
    result 1 6014200 65536 1026820273.1812149003 505491099.301042205

A case is its number, its type, the kind of its data, the generator and
the seed, how many nanoseconds to keep repeating it at the least, how
many parameters, and the parameters. A result is the number, the
nanoseconds of the fastest batch of repetitions, how many repetitions
that was, a checksum of the data and one of the result. `error`, the
number and a reason says a case could not be taken, and `quit` ends the
shim. `ShimProtocol` is the definition.

Asked for `values` in place of `case`, a shim works the case out once
and answers with `values`, the number and how many, and then each value
of its result on a line of its own, as the bits of a double in sixteen
digits of base sixteen, whatever the case's type: nothing rounds them
on the way.

    values 2 double wide lehmer 7 0 3 1 1 2
    values 2 1
    C048A7B160000000

The generator `lehmer` is 48,271 times the last value modulo two to the
31st less one, started from the seed: every language works it out alike,
as no product of it leaves 64 bits. A value is that over the modulus,
less a half; the kind `wide` takes a second value for a power of two
from the minus 20th to the 20th. The first matrix is made first, a
column after another, then the second.

**A shim written in C# refers to the driver** and is its data and the
thing it times, no more: `Shim.Run` speaks the lines, `Shim.TimeFastestBatch`
times, and `LehmerGenerator` and `BitChecksum` are the generator and the
checksums. [`KernelShim`](suites/matmul/shims/kernel/KernelShim.cs) is
one. A shim in another language writes its own of each, as
[`matmul.f90`](suites/matmul/shims/fortran/matmul.f90) does, and the
checksum of its data says whether they are the same.

## Adding

- **A case or a scan**: a line of a file under a suite's `sets`. A scan
  gives a case for every value of its range; a parameter is a number,
  or `n` where it follows the range. A set whose parameters are of
  several kinds says how many stand together, `"nameGroups": [ 3 ]`,
  and a case's name then has a colon between the groups.
- **A contender**: an entry of `suite.json`, with the command that
  builds its shim and what it is run with. One built of a source that
  is there already is its flags and nothing more.
- **A suite**: a folder under `suites` with a `suite.json`.
