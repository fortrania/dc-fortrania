# A program and its host: what is planned

What is open of a library and its context, a pool of contexts, the
environment, a setting for each variance, the functions of the language
as the library's own, the flags of the IEEE modules, what an operation
of several calls keeps and where, and settings by platform. One of
the parts of what is planned, which [`PLANNED.md`](../../PLANNED.md) lists;
what is built of the same is in [`docs/design`](../design).

## A library and its context: what is open

[*A library is given the libraries it calls into, and asks
its context for none*][] and [*A procedure is passed as its address and what
it belongs to*][], has what is built. Left open:

- **How the local buffers are pushed and popped for a host's method**
  that calls back into a library. It does so itself today, on a context
  it knows.
- **Whether a library can be disposed.** Each program unit's saved state
  is a piece carved from blocks of the context's, beside the pieces of
  other libraries, so a library cannot give its own back unless its
  units are carved apart; the test a routine already makes on first use
  could refuse a library that was disposed, at no cost to a call. But the files it opened stay
  the context's, open until that ends, and what it shares is not its to
  free; so it would give back memory and nothing else. Not planned
  until a host is seen to need it.
- **An interface for the context.** A context is where a library runs
  and no longer where it finds the others, which is what an interface of
  it would have to be of. To be looked at with the group of contexts
  that `ROADMAP.md` has under coarrays.
- **Sharing by choice is the group's**: contexts that share what they
  are told to, `COMMON` or a coarray, and nothing else. It is to be
  designed when the next standard is, since coarrays, a pool of contexts
  and two libraries of a class that want files of their own want the
  same thing of it.
- **Procedures of the form another translator writes**, static and with
  no context, a procedure passed as an address alone: a layer of
  forwarders over a translated library, with a context of its own. Not
  planned until something written against such a translation is to call
  ours.
- **A project is to say which translation of it this is, and a caller
  which one it was translated against.** A project translated against
  another's summary takes from it how much of the arena a call into the
  other can need and what its procedures do with their arguments. Where
  the other is translated again and its summary changes, and the caller
  is not, the caller runs on what no longer holds, and nothing says so.
  - **The id is worked out from the summary**, a hash of what a caller
    can see, as a property of `IFortranProject`: it is the same for the
    same translation and changes only where a caller would have to be
    translated again, so no file changes for its sake.
  - **A caller's project records the id of each project it calls
    into**, and a context refuses, where a library is made, one whose
    project is not the one recorded, naming both.
  - **What goes into the hash** is to be settled first: all of the
    summary, or what a caller reads of it.

## One caller at a time, and a pool of contexts

A context is not safe for two callers at once, since the routines of its
libraries share state. A managed layer over them is to detect it: each call
marks the context as in use with an interlocked exchange and fails if it
already was, at a cost of a few nanoseconds, with an option to turn the
check off. It is not
tied to a thread, because code that awaits may resume on another thread and
still be one caller. The translated layer below has no such check.

A context also holds the kernels loaded into its libraries, so making one
for each request of a server means loading them again each time. The
fitting pattern there is a factory that keeps a pool and lends from it, and
what it pools is contexts, each whole with its libraries, never a library
by itself: a library is nothing without the context it was made over, and
the libraries of one context belong together.

The factory is told once how a context is made and which kernels it is to
hold. What it hands out is a lease: the caller uses the context's libraries
through it and disposes it, which gives the context back, so a lease can be
registered with a dependency-injection container as a transient or a
per-request service and ends with the request. Before a context is lent
again its error state is reset. Open questions for when it is built: what
happens to a context whose borrower loaded or unloaded kernels or changed
the kernel pool, discarded or restored; how many contexts the pool keeps
and whether a caller waits or gets a new one when all are lent; and whether
a context with its kernels loaded can be copied, block for block, more
cheaply than a new one can load them.

The factory is not the toolkit's alone, since any translated program is
hosted the same way. It is to be a project of its own beside the runtime, a
hosting package, which also takes what spans contexts: settings read from
the host's configuration, memory shared between them, and registration with
the usual container. The translator and the runtime depend on none of it.

## A context's environment variables

`GETENV` reads the process's environment today, wherever the context is.
A context is to have environment variables of its own, as it has a command
line:

- **`FortranContextOptions.EnvironmentVariables`**, an
  `IReadOnlyDictionary<string, string>`. Left `null`, the context passes
  every name through to the process's environment as it is when asked, as
  it reaches the file system. Given, the context has exactly those, and
  nothing of the process's: a host that wants both copies the process's
  and adds its own.
- **A name is compared as the context's system compares it**: without
  regard to case where `IsOSPlatform("windows")`, with regard to it
  elsewhere.
- **`FortranContext.GetEnvironmentVariable(name)`** answers in either case,
  `null` for a name with no value, and is what `GETENV` calls. A plugin's
  code reads a library's parameters through it, so that a host sets them
  as it sets the variables.
- **Text, not objects.** `GETENV` gives text, so a value of any other type
  would be made text to reach it; a plugin that wants a number reads one.

## A setting for each variance from the reference compiler

The runtime follows the reference compiler wherever a program can tell the
difference, and [`VARIANCES.md`](../../VARIANCES.md) lists the places where it
does not. Each of
those was chosen for a library hosted in another program, and a FORTRAN
program translated to run on its own may count on what the compiler does.

So each entry of that list is to get a setting that turns the compiler's
behaviour back on, when a program is met that needs it and not before, with
the library's choice as the default. The settings belong with the rest of
what the runtime is told, *Settings for what differs by platform*, and a
program translated as an executable may want them all on at once, as one
choice of the translator's.

**A second compiler says which of them a program may count on.** Where
Intel's compiler does what the reference compiler does, a program written
for either may rely on it, and the setting is worth having; where the two
differ, no program that runs under both can, and what the reference
compiler does there is as likely an accident of its library.
`VARIANCES.md`, *Set against a second compiler*, has what was seen for
the rows of input and output measured so far. The rest of the rows are to
be measured the same way before any gets its setting.

**The other kind of row wants a setting too.** `VARIANCES.md`, *Where a
result is one of several*, lists what differs between right
implementations and not from the reference compiler: which library
answers for a function, whether a product and a sum are one step, how a
hypotenuse is worked out. There the reference compiler's digits are the
default, and a setting would choose the more exact way or the faster
one. Each is a setting of its own and is added when a caller asks for
it, with what it costs or gains measured; a caller who turns one on has
left the digits of the reference compiler, and the comparison with it no
longer holds for that translation.

## The functions of the language are to be the library's own, where a caller wants one result everywhere

`SIN`, `EXP`, `LOG` and the rest of the functions on real values are
written today as the platform's own, which takes them from the system's
library: their last digit is the system's. `ERF` and `ERFC` are not: they
are the numerics library's, ported to the bit from FreeBSD's C library,
and the same on every system.

- **The rest are to follow the same way**, each ported with the routine
  for single precision beside the one for double, as that library has
  them, and each held to the original by its bits and by the flags it
  raises.
- **What it buys**: output written once by the reference compiler's
  program on that system can be kept, and a translation held to it to
  the bit on any system. Tried for the three functions ported: no bit
  differed in 51,170 values of double precision and 51,176 of single.
- **What has to be settled first**:
  - **A function of constants.** The reference compiler works one out
    as it compiles, rounded correctly, which is not always what its
    library gives as the program runs. The translator would have to do
    the same, or leave such a call to the program.
  - **Which routine each level of accuracy takes.** The first level is
    the routine the reference compiler's program calls there. For the
    levels above there are routines that are nearer, faster, or both: a
    table of powers and a short polynomial; no table at all, which runs
    over many numbers at once on any processor; and a result rounded
    correctly, which is one result by definition and not by library. A
    trial is to set them against each other for accuracy and speed, on
    more than one kind of processor, before any is taken.
  - **What it costs.** The ported exponential took about twice the
    platform's a call, timed roughly.
- **A function over an array** is a loop of the function of one number
  today. A form over many belongs to the kernel, with the bits of the
  function of one number at the first level.

## The flags of the IEEE modules are to be kept in software, for the units that ask

Fortran 2003 has three modules for IEEE arithmetic. A program reads and
sets through them what a processor notes of its arithmetic: five flags,
invalid, divide by zero, overflow, underflow and inexact; how a result
is rounded; and whether a flag raised stops the program. The platform
gives no way to the processor's own flags, and assumes one way of
rounding throughout. Decided with the functions above, ahead of the
modules themselves:

- **Flags are kept by the runtime, not read from the processor.** A
  function of the numerics library already tells the flags it raises to
  whatever it is given, and tells nothing where it is given what ignores
  them: its routines are written once for each case, so a caller that
  reads no flag pays nothing.
- **A unit that uses the modules is translated to ask, and no other.**
  That is known when translating, from its `USE`. In such a unit a
  function is called with the context's flags, and the unit's own
  arithmetic is followed by a test of its result: an infinity or a value
  that is not a number where the operands were neither.
- **A setting is to choose how far that goes**: the units that use the
  modules, which is the default and costs nothing elsewhere; or every
  unit of a source, for a program that reads a flag raised in what it
  calls. A flag raised in a unit translated without the tests is not
  seen, where a processor's would be: a row of `VARIANCES.md` when it
  is built.
- **Overflow, divide by zero and invalid first.** The standard requires
  the first two, and each of the three is one comparison. Underflow is
  decided when the modules are built.
- **Inexact is declined at first.** The standard lets a processor say
  it does not support a flag, `IEEE_SUPPORT_FLAG`, and inexact would
  want the rounding error of nearly every operation worked out. A
  program that requires it, by a name taken from `IEEE_FEATURES`, is
  refused by name. The library's functions raise it all the same, where
  their originals do.
- **A flag that stops the program is an exception of the runtime's**,
  thrown where the flag is raised, for a unit that has turned halting
  on. The standard lets halting come some time after the flag: to be
  read again before it is leaned on.
- **Another way of rounding is to be worked out in software**, an
  operation's exact rounding error and then one step up or down, for the
  units that set one. The processor's own setting is never touched: the
  platform assumes it.
- **Over many numbers at once**, a flag is a mask gathered across the
  loop and looked at once after it: a flag stays raised whatever comes
  after, so nothing is lost by looking late.
- **At a level of accuracy above the first**, a sum is taken in another
  order, and what overflows on the way is that order's: the flags are
  those of the order taken.

## A statement on a unit that has one not ended is to be refused, and what else is of several calls is to keep its own

Some operations are several calls with the program's own code running
between them, and a `READ` or `WRITE` is the largest: a call that begins
it, one for each item, one that ends it. What such an operation keeps
between its calls has to be its own, since the code between may begin
another. Every `READ` and `WRITE` keeps its own, in a value its method
holds: `docs/design/input-output.md`, [*A formatted `WRITE` to a unit
is a value its method holds*][]. Left open, as decided with the owner
on 2026-12-28:

- **A statement on a unit that has one not ended is refused**, in the
  runtime and in a translated program: `docs/design/input-output.md`,
  [*A statement on a unit that has one not ended is refused, by a note
  that does not outlive the call scope it began in*][]. Left of it is
  the item below on a host's code.
- **What a statement as a value costs is to be timed again on hosted
  machines.** It was timed on one machine.
- **A host's code that the runtime itself called, a writer or a
  stream, and that catches what a routine it called threw inside a
  statement's list**, and goes on: the statement the routine left has
  its note in the call scope that is still entered, and the unit
  refuses until that scope is left. It is a call that comes back in
  from a handler: [*A call scope is to have the frames too, and a call
  that comes back in from a handler one of its
  own*](#a-call-scope-is-to-have-the-frames-too-and-a-call-that-comes-back-in-from-a-handler-one-of-its-own).
- **The order of the work**: the translator's part next; then what is
  of the same shape and still to come, each when it is reached.
- **What is of the same shape already, and right**: text joined by `//`
  is a value passed from call to call; the memory a call takes for its
  arrays is given back to a mark the call holds; and the copy of the
  kept variables for a call that may come back in is opened and closed
  around that call.
- **What is of the same shape and still to come**, each to be looked at
  with this in mind when it is reached:
  - **What a statement notes for a message**, its unit, its record and
    its program unit, is the context's too, and a statement inside
    another leaves the outer one's message naming the wrong ones. It
    goes with the statement's value.
  - **The modes of the IEEE modules**, rounding and halting, are to be
    as they were when a procedure returns, and a flag that signals as a
    procedure is entered is quiet inside it and signals again after:
    kept and put back around a procedure, where the flags above are
    built. A flag raised inside stays raised for the caller.
  - **Input and output of a derived type by a procedure of the
    program**, of Fortran 2003, is a statement that runs inside another
    and has to reach it: the outer statement's value is what the inner
    is given.
  - **A host's own code called in the middle of a statement**, a
    handler for a file that closes among them, may call translated code
    that reads or writes. It is the same nesting, entered from outside.

## A call scope is to have the frames too, and a call that comes back in from a handler one of its own

A call from outside runs in a call scope, entered by one wrapper for
whichever features a procedure needs, but for the frames; and more
will need the same: the modes of the IEEE modules, and what later
standards bring. `docs/design/runtime.md`, [*A call from outside runs
in a call scope, which a context enters for a procedure in one
way*][], has it. Decided with the owner on 2026-12-28, for what is set
up once for a call from outside; what a procedure gives back at every
call of its own is no part of it. Left, in order:

- **The frames are to be the third feature.** The translator writes
  one wrapper for a procedure, `_NAME_scoped`, for the arena's copy
  and the following of data transfer; a procedure that takes frames
  has a wrapper of its own beside it still, `_NAME_with_frames`. It
  lets go of every frame where the others close one level, which is to
  be worked through.
- **What a call from outside costs through the one wrapper is to be
  timed alone on hosted machines**, and a call by name, against what
  was written before it. The reference sources' tests have the cost of
  all of it together, in `docs/design/runtime.md`.
- **A call that comes back in from a handler of the runtime's is to
  have a call scope of its own.** One that comes back through a
  procedure argument has. A host's writer, stream or provider of files
  that the runtime calls during a statement, and that calls a procedure
  of the library by its name, does not suspend the scope: the procedure
  shares the buffers of the call that is running, and a statement it
  leaves unfinished keeps its unit until that call ends.
  - **The input and output's calls out are to suspend the scope** as a
    call through an argument does, where the cost is nothing beside a
    statement's.
  - **The heap's and the clock's are to say that they do not call
    back**, in what a host is told of them.
- **What a procedure with no buffers costs where it calls ones that
  have, while the scope is suspended**, is to be measured on the reference
  sources' tests: each such call opens a copy of its own, where one
  copy was opened for the procedure passed.

## Settings for what differs by platform

Where the reference toolkit differs by platform in a value and not in logic,
the longest file name and the most files open at once, the value is to come
from a settings class the runtime is given, with the larger of the
reference's values as the default, in place of a constant in translated
code. `docs/rules/portability.md`, *Where a program differs by platform*,
has the kinds of difference and how each is answered.

[*A library is given the libraries it calls into, and asks its context for none*]: ../design/runtime.md#a-library-is-given-the-libraries-it-calls-into-and-asks-its-context-for-none
[*A procedure is passed as its address and what it belongs to*]: ../design/language-77.md#a-procedure-is-passed-as-its-address-and-what-it-belongs-to
[*A formatted `WRITE` to a unit is a value its method holds*]: ../design/input-output.md#a-formatted-write-to-a-unit-is-a-value-its-method-holds
[*A statement on a unit that has one not ended is refused, by a note that does not outlive the call scope it began in*]: ../design/input-output.md#a-statement-on-a-unit-that-has-one-not-ended-is-refused-by-a-note-that-does-not-outlive-the-call-scope-it-began-in
[*A call from outside runs in a call scope, which a context enters for a procedure in one way*]: ../design/runtime.md#a-call-from-outside-runs-in-a-call-scope-which-a-context-enters-for-a-procedure-in-one-way
