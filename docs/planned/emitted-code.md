# The code that is written: what is planned

A tree between the analysis and the writers, what could be written more
simply, a checked build, a format read once, measurements still to make,
and a variable off its alignment. One of the parts of
what is planned, which [`PLANNED.md`](../../PLANNED.md) lists; what is built
of the same is in [`docs/design`](../design).

## A checked build stands in for the bounds checks

[*Every argument is an address*][], has why every
argument is an address and what follows from it. Not built:

A wrong index through a pointer corrupts memory silently, so a
translator fault would surface far from its cause. Most arrays in a
source do have declared dimensions, and in a checked build the translator
emits a test of each index against them that fails at the faulty
statement. The regression tests are to run against the checked build;
the published package is the unchecked one.

It is also where the stack is looked at before it runs out. A call from
outside, a call through a procedure argument and a procedure that calls
itself are to ask, as a call scope is entered, whether the stack has room for
what the call needs, and fail with an error a host can catch where it
has not: the platform ends the process on a stack that ran out, and
lets no program catch it.

- **The platform's own test says whether a fixed margin is left**, the
  same whatever the thread's stack: some 129 KB before its end in a
  trial, of which 60 KB more could be used and 120 KB could not.
- **The translator knows what a chain of calls needs for its local
  buffers**, and that is less where a context keeps them in the arena.
  A need above the margin cannot be tested without the stack's end,
  which the platform does not give in one way everywhere.
- **What it costs a call is to be measured**; a trial on one machine
  could not tell it from nothing.
- **It does not see the stack used beneath it** by a host's own method
  or by code that is not translated.

Where the language has pointers, the checked build keeps the blocks a
program allocated and has not given back, and says: of each still held
when its context is disposed, where it was allocated; of a read or a
store through a pointer to a block given back, where; of a block given
back twice, or one given back that `ALLOCATE` never gave, a section or a
variable that is a `TARGET`, where. The language asks none of that of a
compiler, and a program that does any of it is wrong; this is to find
it, as a checker of memory does for a native program.

It is the same translation with tests added. The checked ways of reaching
memory under *The language written and the safety of what is written are
two choices* are another thing: they change how an argument is passed.

## A tree between the analysis and the writers

The emitter once turned the analysed program into C# text in one step, so
that what it decided and what it wrote were mixed. The round for speed
put a tree in between, and is built on it:

    parse → analyse → lower to the program tree → passes → a writer

**The program tree is the program after lowering, with nothing of
FORTRAN's left in it.** Blocks, assignments, calls, loops and
conditionals; storage, as locals and saved state; typed
memory, as addresses and offsets; calls into the runtime, for text and
for input and output; and comments, as nodes of their own, so that they
pass through every stage. It is the translator's own, and so its shape is
ours, which is why the emitter writes text and not the C# compiler's
tree; see *Back ends beyond C# source*.

**A pass takes a tree and gives one.** `docs/design/emitted-code.md` has
those there are, under [*A program unit is a tree before it is a
file*][]. Still to become passes:

- joining constants, which the emitter does as it builds the tree;
- the SPICE tool's platform rewrite, which becomes a pass the tool gives
  the translator rather than a second reading of its output; *Settings
  for what differs by platform* is the runtime's side of the same.

**A writer only writes.** Each is a walk over the tree, choosing no more
than spelling and layout, and the C# writer is the first.

**It is not the framework's CodeDOM, though it is the same idea.** CodeDOM
was one tree with a writer for each .NET language, and it has nothing for
what the translation is made of: no pointers, no `fixed`, no `stackalloc`
and no UTF-8 literals, each of which would be a snippet of C# text in the
tree. Nor does it change any more. Its neutrality was also only as wide as
what its languages shared, and so is this tree's: a writer for another
language needs a runtime in that language too.

**F# and Visual Basic are tried while the nodes are designed.** Not as
writers yet, but as a check that the tree is a common core with small
variations rather than C# in disguise. A few of the samples are written
by hand in each, to find what the core must not take for granted:

- **F#** has pointers, but a read or a write through one is a call of
  its native pointer functions rather than an operator. Its functions are expressions,
  with no `return`, `break` or `goto`, so an early exit is a flag or a
  restructured loop.
- **Visual Basic** has `GoTo`, `Exit` and `Return`, and no pointers at
  all; there, the managed-array shape under *Back ends beyond C# source*
  is the answer.

Each writer says which of these it has, pointers, jumps and early exits
among them, and a pass lowers what it lacks into what it has before the
writer sees the tree. Which differences the core holds and which a pass
removes is what the hand-written samples are to settle.

**How far it is.** The tree is built, and the design has it under *An
expression is a tree before it is text* and *A program unit is a tree
before it is a file*: the emitter makes a tree of each program unit, and
the C# writer gives the same files, to the byte, that the emitter gave
before it, over the toolkit's 2,215, in no more time. What is left of
this section's plan:

- **Where a blank line goes among comments** is decided as the comments
  are added, from what stands before them, and is in the tree as a node.
  A pass that adds or takes away a statement beside a comment would
  leave the spacing as it was; the rule is to move to the writer when a
  pass first does that.
- **Types and parameters are text in the tree**: `double*`, `int n`, as
  C# spells them. A writer for another language needs them as nodes.
- **The part of a class that belongs to no program unit**, how an
  instance is made over its context, is still written as text.
- **The settings name no pass of a user's own**, and the tree is not
  public. The settings that switch a pass of the translator's off are
  in `docs/design/translation.md`, under [*What is translated is set
  out in settings files, and the project is its own*][].

**Opened to others last.** Once the tree has settled under the C# writer,
it is the published interface for tools of others: its types public in
the translator's package, so that a .NET tool takes and gives trees in
memory, and a JSON form over them for tools in other languages, with a
schema and a version in each file. Each published node is a promise, and
the reason this waits for the cleanup round.
After that, a translation's settings may name passes of a user's own, to
run before or after a stage.

## More that the translator can write more simply

What keeps the behaviour exactly is done without a setting, as
the design has it under *Constants are joined when translating*; each of
these is known when translating, and each that is made for speed comes
with its measurement, as `docs/rules/performance.md` asks. A number is the
same only if it is the same bits the reference compiler gives, so a
rewrite of arithmetic is checked against that compiler and not argued.

- **A `SELECT CASE` of many cases as the target language's own
  statement for choosing.** It is a block `IF` now, each case tried in
  turn. Where every case is a whole number or a run of them known when
  translating, and they are many, the statement of the target language
  reaches the case in one step. To be measured first: none of the
  libraries counted has more than four cases.
- **What a constant was worked out from, said beside it.** A named
  constant given by an expression is written as its value, `const
  double tsml = 1.49E-154`, and so is what `KIND` gives; the expression
  is gone. A note beside the value is to say it, as a place in the text
  block has its text beside it. It wants what the translator has not:
  an expression written out again as the language writes it, which the
  messages could use as well.
- **A character value compared with another.** Done for equality,
  against a constant or a variable; the design has it under *Equality
  of character values is tested as equality*. An ordering, `NAME .LT.
  'K'`, still goes through the runtime's comparison, and is rare.
- **A character value assigned.** One character to one is a store, and
  the runtime moves short values itself; the design has it under *A
  short character value is assigned without the framework*. Left as
  calls: one character taken from a value whose length is not known when
  translating, and a blank assigned to a whole variable, which is a copy
  of one byte and a fill where a fill alone would do.
- **A whole array copied or cleared by a `DO` loop.** Done for the
  plainest loop; `docs/design/emitted-code.md` has it under
  [*A loop that copies or fills an array is done at once where it is long*][]. A loop over part of an
  array, one with a step, and one that copies character elements are
  left as they are.
- **A whole power of an integer known when translating.** A real raised
  to 2, 3 or 4 is done, in the runtime and not by a pass; the design
  has it under *An integer power multiplies, in the reference compiler's
  order*. An integer raised to such a power still goes through the
  runtime's loop, but for the square of a constant or of a plain name,
  and is rare in the reference sources.

The toolkit's translation is the measure of which are worth it: each is
counted there before it is built, as the joined constants were.

## A format written in the source is to be read once, where it stands

A statement gives the runtime its format as text, and the runtime finds it
among the few it keeps as read. For a format that is a constant of the
source, which most are, the translator could write one read form for the
place the statement stands at, made the first time it is reached, and
give the statement that: nothing to look for, however many formats a
procedure has. Asked for by the owner on 2027-01-01, to be done after
the corpus work; nothing of it is built.

- **It is on unless a setting of the translation turns it off**, as the
  gathering of a library's text is: what it writes is more code, and a
  project may want the plainer form.
- **A format put together as the program runs stays as it is**, found by
  what it says among those kept.
- **Measured first, `FormatLookupTrials`**: a line of three short texts
  written by the format found first among the eight kept, the nearest
  there is to one given outright, in three rounds of 300 pairs on a
  hosted machine, an Intel Xeon Platinum 8370C. By the format found
  last it took 1.18 to 1.21 of that, some 24 ns of 122; by a format
  read at every statement, as each is where a procedure uses more than
  eight in turn, 3.29 to 3.35. The eight were of one length, so that
  each had to be looked at, and the line is a short one: before a line
  of numbers the share is less. What there is to gain is under a fifth
  of a short statement where its format is kept, and over two thirds
  where it is not.
- **The read form becomes a type of the runtime that others see**, where
  it is the runtime's alone today.

## Measurements still to make

[`docs/rules/performance.md`](../rules/performance.md) asks that a change
made for speed come with a benchmark, and `tools/trials` is where one
is written. These are the questions it is to answer next, each a change
that is not to be made before it does. A question that is answered leaves
this list, for the design where the answer shaped the code.

- **Arguments by value.** Analysis says which arguments a procedure never
  writes. A method now keeps a scalar argument in a local,
  [*A scalar argument is kept in a local*][], so the reading through an
  address is gone where it cost most; what is left to gain by passing
  such an argument as a value is the caller's side, a value in a register
  for a variable given an address, and is not known. It would change
  every such signature.
- **Whose arguments a call writes, more closely.** What a procedure does
  with an argument errs toward more: one passed down to a procedure that
  calls what it was passed counts as written. Calls are listed as
  breaking FORTRAN's rule on arguments for that alone, and their
  procedures left without locals. Counting what the reference sources
  list so, and what a closer answer would free, comes first. What is
  known without counting: the answer cannot be made close for a library.
  Which procedure a procedure argument stands for is settled by whoever
  calls, another project among them, so a library translated alone has
  to take such a call as writing what it is passed. A closer answer is
  for a program translated whole, which has every caller before it.
- **Saved state.** The two questions at the end of *Saved state is placed
  at translation and loaded at run time*, in `memory.md`, are answered on
  Windows and for the reference sources: `docs/design/emitted-code.md`,
  [*A block of kept variables holds no memory until it is written to*][].
  Left: the same on Linux and macOS, and what many contexts made
  and disposed one after another pay, which *A context's native memory
  comes from one heap* is about.
- **Callbacks from native code.** What the two transitions cost when a C
  program passes one of the library's own exports as a callback, against
  the direct managed call, in a search that calls it per step.
- **Converting text at the managed boundary.** What turning a short .NET
  string into bytes costs per call, which is the whole case for *A variant
  with 16-bit characters*.
- **`MOD` of real values.** It is C#'s `%`, which the runtime does by a
  call to `fmod`, and SPICE reduces angles and times with it. `fmod` is
  exact, so only an exact form may take its place, or the results move;
  the question is whether one is faster.

The functions of the mathematical library are not among these. `SIN`,
`EXP`, `ATAN2` and a real exponent call the platform's C runtime, as the
reference compiler does, which is why the two agree bit for bit; a
faster form of our own, or `Math.FusedMultiplyAdd` where the reference
compiler multiplies and adds apart, would give that up. A form of our own
that gives the same results on every platform would be a variance to
offer, not a measurement to make.

## A variable off its alignment is read as unaligned

`docs/rules/portability.md`, *Alignment*, has why: 32-bit ARM needs a
floating-point value, and a 64-bit integer loaded as a pair of words, at a
multiple of 4. Every type the translator handles is 4 or 8 bytes, or two
of 8, so three things put one elsewhere, and the offsets of each are known
when translating: an `EQUIVALENCE` that shares a `CHARACTER` variable with
a number; a number of a common block that the language puts straight
after one of another size; and a variable of 4 bytes passed where a
procedure takes a `DOUBLE PRECISION` argument. The translation reports the
first two as `unaligned-variable` and the third as `widened-argument`, and
writes each as it writes any other.

- **Each such variable is read and written through `Unsafe.ReadUnaligned`
  and `Unsafe.WriteUnaligned`**, at that place alone, and everything else is
  written as it is now. There is no setting for it: on x64 and ARM64 the
  just-in-time compiler is expected to turn the two into the plain load and
  store, so the code runs as fast everywhere and correctly on 32-bit ARM
  besides. The benchmark project is to confirm that from the code it
  generates.
- **Passing one as an argument copies it.** The procedure called reads its
  argument with plain loads, so the caller passes an aligned copy and
  copies it back after the call when the argument can be written.

Not built until a program needs it. A type of fewer than 4 bytes, should
`INTEGER*2`, `LOGICAL*1` or `BYTE` ever be read, would be a second source.

[*A scalar argument is kept in a local*]: ../design/emitted-code.md#a-scalar-argument-is-kept-in-a-local
[*A block of kept variables holds no memory until it is written to*]: ../design/emitted-code.md#a-block-of-kept-variables-holds-no-memory-until-it-is-written-to
[*A program unit is a tree before it is a file*]: ../design/emitted-code.md#a-program-unit-is-a-tree-before-it-is-a-file
[*Every argument is an address*]: ../design/emitted-code.md#every-argument-is-an-address
[*What is translated is set out in settings files, and the project is its own*]: ../design/translation.md#what-is-translated-is-set-out-in-settings-files-and-the-project-is-its-own
[*A loop that copies or fills an array is done at once where it is long*]: ../design/emitted-code.md#a-loop-that-copies-or-fills-an-array-is-done-at-once-where-it-is-long
