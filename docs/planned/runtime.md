# A program and its host: what is planned

What is open of a library and its context, a pool of contexts, the
environment, a setting for each variance, and settings by platform. One of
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

## Settings for what differs by platform

Where the reference toolkit differs by platform in a value and not in logic,
the longest file name and the most files open at once, the value is to come
from a settings class the runtime is given, with the larger of the
reference's values as the default, in place of a constant in translated
code. `docs/rules/portability.md`, *Where a program differs by platform*,
has the kinds of difference and how each is answered.

[*A library is given the libraries it calls into, and asks its context for none*]: ../design/runtime.md#a-library-is-given-the-libraries-it-calls-into-and-asks-its-context-for-none
[*A procedure is passed as its address and what it belongs to*]: ../design/language-77.md#a-procedure-is-passed-as-its-address-and-what-it-belongs-to
