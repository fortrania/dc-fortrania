# A program and its host

What a translated library is to the program that hosts it: libraries and
contexts, options, what is thrown, threads, and what the context supplies.
One of the parts of the design, which [`DESIGN.md`](../../DESIGN.md) lists.

## A translated library computes, and is handed everything else

What the libraries a FORTRAN program is linked from share, they share
because they are one process: one set of units, one screen and keyboard.
Here that is a `FortranContext`, and a translated class is made over one: a
library that calls into no other takes the context in its constructor, and
keeps the context's memory and its input and output. Beyond what its
routines keep between calls, an instance owns nothing and decides nothing;
whoever makes the context chooses where files come from and where the screen
goes, and disposes it. Two libraries made over one context are two parts of
one program, and see the same unit under the same number. Two contexts are
two programs that know nothing of each other, on as many threads. The
class's one file that belongs to no unit holds that constructor.

## Every translated class derives from `FortranLibrary`, and is an `IFortranLibrary`

What is the same for every library is the runtime's and written once: its
context, `Context`, the refusal of a context that is not there, and the
making of a library on those it calls into, which holds them to one context.
What a library computes and what it keeps between calls is its own class's,
with the context's memory, its input and output and its local buffers kept
in fields of its own as they were, since its procedures read them on every
call. `IFortranLibrary` is what every library is, whatever its class, for
code that holds libraries of several; `IFortranLibrary<TSelf>` adds how a
context makes one of a class. What a library's class is apart from any
instance, its name and its program units, is `FortranLibraryInfo`, which had
the name `FortranLibrary` until an instance's base class took it.

## A library is given the libraries it calls into, and asks its context for none

The emitter is told which other libraries the one it writes calls, and a
name the library does not define itself is looked for in them. Such a call
is written on a field of the class that holds the other library, which the
constructor was given. So what a library calls into is said by its
constructor and found by nothing, and the context is where a library runs
and not where it finds the others.

- **It is given only those that none of the others reaches, and reads the
  rest from them.** Each class has a property for every library it was
  made on, as it has its context: a test program that calls its
  utilities, and with them the library they are written for, takes the
  utilities alone, `new TSpiceMain(testUtil)`, and reads the library from
  them. Whoever makes the libraries of a program by hand cannot then give
  two of them different libraries of one class. Which library a library
  of another project was made on is in that project's summary, with its
  procedures.
- **Those it is given are of one context, or the constructor refuses**,
  naming the library that is of another and the one it differs from; the
  class every library derives from does it. What a context holds for all its
  libraries is then theirs together: the files and their units, the
  local buffers, and the common blocks, which FORTRAN shares by name
  across a program.
- **Two libraries that call each other are refused when they are
  translated**, each named, with the advice to declare their sources as
  one library: neither could be made first. It can only happen within a
  project, where the settings chose the split, and projects that call
  each other were refused already. Sources of one library call each other
  as they like. They were allowed while a library asked its context for
  the other on first use; no library translated so far had them.

## A context makes a library the first time it is asked for it, and knows no other

Every emitted class says how it is made over a context, through a static
member its interface requires, `Create`, which the translator writes knowing
what the class's constructor takes: it asks the context for each library the
class is given. So `GetOrCreate` needs no reflection and nothing registered
beforehand, it is to the context what resolving a singleton is to a
container, and a program is one object to its host, the context, whose
libraries pull in what they call into. `TryGet` gives the library of a class
where the context has made one, and makes none.

- **A constructor adds nothing to the context.** A library made by its
  constructor is its maker's alone, and asking the context for one of its
  class makes another. A library added itself when it was made, and one
  made by hand first was the one `GetOrCreate` gave; that went with the lookup,
  since a library that is given what it calls into has no use for being
  found.
- **A second library of a class in one context is allowed, with what it
  shares as its limit**, and each constructor says so in its remarks:
  whoever makes one sees to it that the libraries of a program are made
  on one another. What a program does with two libraries of a class is
  its author's to decide, who knows the FORTRAN, and this is the whole of
  the choice:

  | | They share | Each has its own |
  |---|---|---|
  | Two libraries of a class in one context | files, units and what `INQUIRE` answers, the screen and keyboard, local buffers, common blocks | what a library saves, its `SAVE` and `DATA` |
  | Two contexts with one `FortranIO` | the files themselves, by the rules for sharing them | units, the screen and keyboard, local buffers, what a library saves |

- **What works so is a library that keeps what it knows in `SAVE` and
  opens no file**: two generators of random numbers, two solvers each
  with a problem of its own, where FORTRAN has the routines copied under
  other names. What does not is one that keeps a table of the files it
  opened, which neither knows of the other's: a library that asks whether
  a file is open is told of the other's unit, and a `STOP` in either ends
  the program of both. Files and the screen are not kept apart for them
  on purpose: units and a screen of its own are most of what a context
  is, so a library that wants them wants a context.
- **Its memory goes back with the context**, and not before.

## A context can be named by a number, and none is there by default

Code that is not .NET cannot hold an object, so a context gives a handle
that stands for it and is turned back into it: a place in a table and the
turn that place is on, so that the handle of a context that is gone is
refused and not taken for its successor's. The runtime has no context of its
own beside those: none is made unasked and none is the process's by default,
since new code has no reason to prefer a call that names no context, and a
default that made itself would hand a library the console and leave to run
commands that nobody granted. The one thing that needs a default, a library
that stands in for a native one under that one's own function names, keeps
one for itself.

## What a file's settings are called follows the platform, and FORTRAN's word gives way once

How a file is treated is said by `FortranFileMemoryMode`, what it has in
memory, `FortranFileAccess`, what a program may do to it, and
`FortranFileMemoryRetention`, how long what is held is kept. They began as
the disk provider's and are named for a file, since the plan
has them said once for every provider.

- **`FortranFileAccess` is what the platform's `FileAccess` is**: read
  and written, read, or changed in memory alone, which the platform's
  mapped files call by the same three names. It is where a host looks.
- **What `ACCESS=` says is `FortranFileAccessMethod`**, sequential or
  direct, and a request's `AccessMethod`. FORTRAN's keyword is
  `ACCESS`, so the name a FORTRAN programmer would look for is the one
  that gave way; the standard's own words for what the keyword says are
  the access method. A call the translation emits still says `access:`,
  as the statement does.

## What a host decides for a program is one object

`FortranContextOptions` holds it, and the clock, the heap and the input and
output a context takes its times, its memory and its files from are given
beside it, to the constructor, in that order. Among what it holds are
the context's name and what else tells it from another, whether the
console is the program's, its command line, whether it may run commands,
what `RECL` counts, how a line ends, and where local buffers are kept,
`LocalBufferPlacement`; the type's own members say all of it. Left as made it
gives nothing but files on disk, and `Standalone` is what a FORTRAN
program run on its own has. A context is made from one. A call inside a
library is unchanged, and one across libraries costs a load of that
member more.

## What several threads may do at once is one boundary

FORTRAN 77 has no threads, and no later standard has two threads of a
program on one unit; what brings threads here is a host with several
contexts that share files through one `FortranIO`. Mostly they read the same
files and write their own. So the runtime promises this, of everything a
context can share, and no more:

1. **Nothing several threads do is unsafe.** Whatever contexts read and
   write of what they share, the runtime reads and writes no memory that
   is not the file's and keeps its own records whole. It holds when the
   host breaks the third rule too. A type that is said not to be safe for
   several threads is taken, on this platform, to give wrong contents or
   an exception and never a fault, and so it is here.
2. **A read is exact while nobody writes that file.** Any number of
   contexts may read one file at once, and each read gives what was last
   written.
3. **A write wants the file to itself to be foreseen.** While a context
   writes a file, another's read of the bytes being written gives what
   was there before, what is there after, or some of each; two writes to
   the same bytes leave one or some of each. A write to other bytes is
   never lost. Keeping contexts apart there is the host's.
4. **A context is never shared.** It serves one caller at a time.

What follows is that no read takes a lock anywhere, a write takes one
only to make a file longer, and a read is not promised a whole record
while that record is being written, unless the `FortranIO` is
synchronized.

## What an object of the runtime is given it leaves, and what it makes it disposes

The runtime has no container of services and refers to none, so how its
objects come by one another is written here once, and held to in every type.
Three rules:

1. **Whoever makes an object disposes it.** An object never disposes what
   it was given through its constructor or a property, since whoever gave
   it may have given it to others.
2. **What is shared is as it was made.** A heap, a `FortranIO` and a
   context say everything about themselves when they are made and change
   nothing of it afterwards. What changes later is what a context does
   with its files, and what a provider holds.
3. **What was made last is disposed first:** the contexts, then the
   `FortranIO` they were given, then its providers. A heap is not
   disposed at all: its blocks are given back by whoever took them.

| Object | Is given | Makes, and so disposes | Changes after it is made |
|---|---|---|---|
| A heap, `IFortranHeap` | nothing; one put around another, that other | nothing: a block is its taker's to give back | nothing |
| `MemoryFileProvider` | a heap; memory a host mounts | the memory of the files programs make | which files there are, and what they hold |
| `StreamFileProvider` | streams a host mounts, each to be disposed or left open as the host says | nothing but the streams it was told to dispose | which streams are mounted |
| `DiskFileProvider`, `ConsoleFileProvider`, `NullFileProvider` | nothing | nothing they keep | nothing |
| `FortranIO` | its options, read once; a heap; its providers; what its rules' conditions name | what it holds of files in memory | nothing; what is kept in memory is let go through `FileEntries` |
| `FortranClock` | a `TimeProvider` | nothing | nothing |
| `FortranContext` | its options, read once; a clock; a heap; a `FortranIO` | its `FortranIOContext`, `FortranHeapContext`, `FortranSharedMemoryContext`, `StaticLayoutArena` and `DynamicLayoutArena`; each library, the first time it is asked for | nothing of its own |
| `FortranIOContext` | the `FortranIO`; a `FortranIO` of its own, `Local`; the writers and reader of the screen and keyboard | its units, and the file of each | all it is given but the first, each read at the next `OPEN` or the next statement |
| `FortranHeapContext` | the heap | every block it took | nothing |
| `StaticLayoutArena` | the context's `FortranHeapContext` | nothing: its memory goes back with it | nothing |
| A translated library | the context, or the libraries it calls into | nothing: its state is the context's memory | nothing |

- **A context is fixed in everything but its files.** Its name, tag,
  properties, operating system, command line and leave to run commands
  are read from its options when it is made, its clock is given beside
  them, and none has a setter: a translated library and a provider are
  handed the context, and neither can give the program a leave its host
  did not. What stays open to change is on its `FortranIOContext`, by
  the host, between calls: where the screen goes, a `FortranIO` of its
  own, and how its next file is opened.
- **A context gives its memory back whatever closing its files throws.**
  A host's handler of `FileClosing` may throw, and so may a file that
  cannot write what it still held. Every unit is closed all the same,
  each counted off its file, the memory is given back, and the first
  exception comes out last. Nothing but `Dispose` gives a context's
  native memory back, so it must not stop half way.
- **A translated library takes what it needs from the context when it is
  made:** the state memory, its region of the arena, and the input and
  output, each kept in a field. Another library it calls is given to
  its constructor and kept in a field too. It is not disposable, since
  it holds nothing that is its own.
- **What only a context makes, only a context can make.** A
  `FortranIOContext`, a `FortranHeapContext` and a
  `StaticLayoutArena` have no public constructor: a host has them of its
  `FortranContext`, and one made by itself would be of no context, with
  nothing a translated library could be made over. They are public as
  types, since translated code and a host call them.
- **What the process holds is nothing of a context's.** The native heap,
  the descriptions of libraries and program units, and the null files
  are one each for the process and keep nothing. The one table that
  names contexts is the handles', which a context leaves when it is
  disposed.

## They fit a host's container as they are, by its usual lifetimes

The runtime needs no container, and nothing in it is in the way of one:

- **A `FortranIO` is a service made once.** It has one public
  constructor, and takes its providers as a sequence, which is how a
  container hands over every provider registered. A container disposes
  what it made in the reverse of the order it made it in, so a
  `FortranIO` goes before the providers made for it, and both after
  every context of a scope: the third rule, with nothing written for it.
- **A context is made for a scope or for each use,** from its options
  and the `FortranIO`, and disposed with the scope.
- **A library is asked of its context,** `context.GetOrCreate<T>()`, which a
  host registers as a service of the scope where it wants a library
  injected by its type.
- **A provider is disposable where it holds anything:**
  `StreamFileProvider` its streams, `MemoryFileProvider` the memory of
  its files, so that a container gives both back when it is disposed,
  and not the collector some time after.

What registers them, and binds the options from a host's settings, is
the hosting package's: [*One caller at a time, and a pool of
contexts*][].

## A constructor of theirs leaves nothing to a default

`FortranIO(options, heap, providers)` and `FortranContext(options, clock,
heap, io)` take the options first and the services after them, every one
of them said, and refuse one left `null`: what a host gives is then what
it said, in its own code as through a container, and nothing is made
behind it. A
`FortranIO` given no providers has none, and one whose options name no
default provider has no default one, where it once made a provider of the
disk's files for itself. The system's own heap is said too,
`FortranHeap.Native`, to a provider of files in memory as to these. The one
parameter that may be left out is the last of a `FortranIO`'s,
`ruleConditions`, what the conditions its rules name stand for: it is code,
which no settings hold, so a host with no such rule has nothing to register.
The program a translation emits says all of it for itself, the disk's
provider as the default one, and so needs no package of hosting.

## A method opens with a verb, and two kinds are left that do not

The C# rules ask it, and a pass over the code renamed what was named for
what it returns, `TypeOf` to `ResolveType` and its like. Two kinds stay as
they are, each decided and not overlooked:

- **A method of the emitter named for the node it makes**, `Binary`,
  `Element`, `Variable`, `Condition`: some hundred of them, each read
  where a tree is put together, `Binary(left, operation, right)`, where
  the class says what is being done and a verb before every one would
  say it a hundred times more. The rules allow the shape, a factory
  under a class that supplies the verb.
- **`Fortran.AddrOf` and `Fortran.SpecOf`, which emitted code calls.**
  `AddrOf` is public and written into every
  translation that has a text constant. It is named as the operation it
  stands for is said, and renaming it would change every translation
  for the sake of its spelling. `SpecOf` is named beside it and for the same reason: it is
  written into every formatted statement whose format is in the
  source, and reads there as what it gives, the specification of the
  text before it.

## A project is an object every library of it gives, and a context tells projects apart by it

A project is what was translated as one: its libraries share the common
block of a name and one region of local buffers. A context has to know
which libraries are of one project, and knows it by an object,
`IFortranProject`, that each library gives as its `Project`.

- **The translator writes one class for a project**, `FortranProject`,
  public, with one instance, `FortranProject.Value`, which every library
  of the project gives. It is written with the project's first source
  by the name of its class, in that source's folder and namespace, so
  that a project translated against another's summary knows where the
  class is. A source may not have a class of that name, nor one named
  `Project` or `Context`, which every library has a property of.
- **It says what is the project's and not one library's**: the projects
  it calls into, `References`, as their own objects; where its
  procedures were written to keep their local buffers,
  `TranslatedLocalBufferPlacement`; and whether it has buffers too
  large for the stack, `HasLargeBuffers`. A library says these once,
  through its project, where every library of a project said them over.
- **It has no name, and no string of a project is written into
  translated code.** A library gives itself where it asks for its
  region or declares a block, `Register(this, …)`, and the context
  reads its project. The object is the identity: a name would be a
  second one, weaker, and of use to a message alone.
- **A message names the library.** Whatever a context refuses of a
  project it refuses while a library of it is being made, so the
  message has the class of that library, by its full name, and of the
  one that came before it where there is one.
- **Two projects compiled into one assembly are still two.** Each has
  its class, in its own namespace, and so its own blocks and region. A
  context does not ask which assembly a library is in.
- **`TranslatedLocalBufferPlacement` is `Balanced` in every translation
  today**; `docs/planned/memory.md`, [*Local buffers: what is not
  built*][], has the translation fixed to one place that would say
  otherwise.

### Trade-offs taken

- **A library written by hand says its project too**, one line that
  gives an object of a class of its own. Nothing is assumed for one
  that says none: a default would put the libraries of every such
  author into one project.
- **The class of a project is public**, where nothing but translated
  code names it, so that a project that calls into another names the
  other's by its class and needs no library of it.
- **A class more in every project, and a file more**, which lies in
  the folder of one source though it is the project's.

## What is public only for translated code is kept out of an editor's list

Translated code is compiled into an assembly of its own, so what it
calls of the runtime is public. Part of that is no use to a host and
would do harm from one: a call the translator writes in pairs it keeps
balanced, or with a layout only it knows.

- **Such a member carries
  `[EditorBrowsable(EditorBrowsableState.Never)]`, and the remarks of
  its type say that it is not meant to be called from a host's code.**
  They are what sets up the memory of a library and its common blocks,
  `StaticLayoutArena.Register`, `DynamicLayoutArena.Declare`,
  `FortranHeapContext.AllocateSavedState`,
  `FortranSharedMemoryContext.DeclareCommonBlock`,
  and `FortranCommonBlock.GetOrAllocate`; what takes and
  lets go of a call's frames, `TryTakeFromStack`, `GetMark`, `Take`,
  `Release` and `Clear` of the `DynamicLayoutArena`; and the call
  scope's own, `EnterCallScope` and its like.
- **What does no harm from anywhere is not marked**: a function of the
  language, a statement of input and output.
- **What the runtime alone calls is internal**, `Push` and `Pop` of the
  `StaticLayoutArena`, which the call scope calls.
- **The attribute states an intent and stops nothing.** An editor
  leaves the member out of what it offers where the runtime is a
  package referenced; a call written out still compiles. What follows
  from a host's call to one of them is outside what the runtime
  answers for.
- **A test holds the list**, `TranslatedCodeOnlyMemberTests`.

## What a running program hands its host is one kind of exception, and what a host does wrong is the platform's

The test is whether a host that calls the runtime as it is meant to be
called could still be handed it, for what the FORTRAN did or met:

- **It could: a `FortranRuntimeException`**, which a host catches to
  catch them all. `FortranIOException` is a statement that failed with
  no `IOSTAT` to tell the program; `FortranStopException` a program that
  ended itself, which is caught with the rest since it too is the
  program's doing, and before them by a host that tells it apart;
  `FortranAllocationException` an `ALLOCATE` or a `DEALLOCATE` that
  failed with no `STAT=` to tell the program.
- **It could not: the platform's own.** An argument that cannot be, an
  object used after it is disposed, a library made on libraries of two
  contexts: these are faults of the host's code, and are thrown as any
  .NET library throws them.
- **What a file's provider throws is the platform's too**, an
  `IOException` and its kinds, since that is what a host's own provider
  is written to throw; the context turns it into a status for the
  program, or into a `FortranIOException` where the statement has no
  `IOSTAT`.
- **Dividing by zero is left as the processor raises it.** Zero raised
  to a negative whole power throws `DivideByZeroException`, as a
  division by zero in translated code does with nothing of the
  runtime's between, and catching that to throw another would cost every
  division.

The translator has the same split within itself, and none of it is seen
outside. A fault of the source being translated, by whichever stage
finds it, is a `FortranDiagnosticException`: the form of a line, a
statement, what the statements mean together, or what the writers cannot
write yet. It is caught where a file or a program unit is done with, and
becomes a message of the run. Any other exception is a fault of the
translator's own and is let through, so that a bug is never reported as
an error at some line of the source. The two bases are named for what
each is and share nothing: the translator's assembly does not refer to
the runtime's.

## A call from outside runs in a call scope, which a context enters for a procedure in one way

Some things are set up once for a call that comes into translated code
from outside it, and let go of however that call ends: a copy of the
arena of local buffers, the following of data transfer on units. What
such a call runs in is its call scope, and each of those a feature of
it, `CallScopeFeatures`. A procedure says which features it needs, a
constant, and the context does the rest:

- **`NeedsCallScope`** says whether one of them is not open, which is
  one small test; **`EnterCallScope`** opens those that are not and
  gives back the scope, a `CallScope`; **`LeaveCallScope`** closes the
  same, the last opened first, in the caller's `finally`. The first two
  are given the features and the region of the procedure's project,
  always: every project has a region, one whose procedures have no
  buffers too, and a way to ask without it would leave the arena out
  without saying so.
- **The two features are `Arena` and `UnitDataTransfer`.** The first is
  a copy of the arena, for a procedure whose buffers have a place in
  it. The second is for a procedure that holds a `READ` or a `WRITE` on
  a unit: the input and output's context is told of the call scope, so
  that a unit's note of the statement running on it is over with the
  call the statement began in; `input-output.md`, [*A statement on a
  unit that has one not ended is refused, by a note that does not
  outlive the call scope it began in*][].
- **The context keeps no list of what is open.** A copy of the arena is
  open for a procedure where its project's region says so, which
  differs by region and by where a context keeps its buffers, and data
  transfer is followed where the input and output's context says so.
  Each feature's own keeper is asked, so that what is said here cannot
  disagree with it.
- **Where a feature cannot be opened, none is left open**: the call
  that asked has no `finally` yet.
- **A `CallScope` is a value given back once, and no `IDisposable`.** A
  copy of it left twice would close what is another call's, which
  `Dispose` promises cannot happen; `EnterCallScope` and
  `LeaveCallScope` promise what they do.
- **A procedure entered while the call scope is suspended is given one
  of its own.** A procedure calls what it was passed through a pointer,
  and what is behind it may be a host's method that calls a procedure
  of the library by its name. The copy of the arena that procedure
  finds open and the data transfer it finds followed are another
  call's: its buffers may have the place of buffers in use, since the
  layout gave it a place by the calls it could read, and a statement it
  leaves unfinished would keep its unit for as long as the other call
  runs.
  - **The way out is marked, not the way in**, since a procedure cannot
    tell who calls it. A call through a procedure argument is
    `SuspendCallScope` as its first argument is given and
    `ResumeCallScope` where it returns: two additions to a number of
    the context's, and no `try`.
  - **The number is how often the call scope now entered is
    suspended**, so that a procedure reads one thing to know:
    `NeedsCallScope` says yes where it is not nought, for data transfer
    always and for a copy where the region takes anything from one, the
    large buffers of a region that keeps the rest on the stack among
    them. `EnterCallScope` sets it to nought, and what the procedure
    then calls by name finds its features open.
  - **A call that suspended a scope and ended by a throw never resumes
    it**, so `LeaveCallScope` sets the number back to what it was as
    the scope was entered, which is the count of the scope further out.
    The `CallScope` carries that with the features it opened.
  - **A procedure that transfers no data on a unit has its call scope
    entered and left where it asks**, the two methods being small
    enough without that to be compiled into the wrapper: nothing can
    fail after its copy is opened. One that does calls methods of the
    context's that have the `try`.
  - **A procedure passed as an argument is called by its name**, by the
    small method whose address is passed, and decides for itself as any
    other does. One that has no buffers in the arena and no statement
    on a unit enters nothing.
  - **A statement on a unit whose statement is running is refused
    still**: the call scope further out is entered, and the unit's note
    of it stands.
  - **Measured, `CallScopeSuspensionTrials`**, a driver that calls what
    it was passed, against a copy opened for every such call by the
    method whose address is passed, as it was before; the ratio of the
    two in 300 pairs, the middle half of the pairs after it, the same
    in three runs to a hundredth or two:

    | What is called | Now to before | Middle half |
    |---|---:|---:|
    | a procedure with no buffers | 0.09 | 0.09 to 0.10 |
    | a procedure with a buffer in the arena | 1.17 | 1.08 to 1.28 |
    | a host's method that does not call back | 1.28 | 1.18 to 1.37 |
    | a procedure by its name, in its call scope | 1.18 | 1.12 to 1.24 |

    The first is a copy of the arena not opened, some 50 ns of 55 on
    the machine it was run on. The second pays the two additions and
    the procedure's own test for a copy it opened before too; it was
    1.34 before a scope was entered where the procedure asks. The third
    is the two additions, on a call of four nanoseconds. The fourth is
    one number more read at every call by name of a procedure that
    needs a feature, against the region alone as it was first written;
    a difference under a fifth in a method of a few nanoseconds is
    where the tool's own notes ask for more than one arrangement of the
    benchmark before it is taken as found. On the procedure and not on
    a program: the reference sources' tests are to say what a program
    pays.
  - **What the input and output calls of a host's suspends the scope
    too, and so does an event**: a file and what a file is made over, a
    writer, a reader or a stream; a provider of files and its
    connections; whoever listens as a file closes or a program pauses.
    Any of them may call back into a library, and a procedure it calls
    is given a call scope of its own.
    - **A file that may be a host's is held behind one that suspends
      around every call to it**, put there as a unit is connected. A
      file of the disk or of memory has nothing of a host's behind it
      and is held as it is, so a statement on one pays nothing.
    - **Here the scope is resumed in a `finally`**, where a call
      through an argument has none: the input and output turns some of
      what a file throws into a status and goes on.
    - **Measured, `HostFileTrials`**, on a file of a host's that keeps
      its bytes in an array: the file with the scope suspended around
      its calls against the same file called with nothing around them,
      in three rounds of 300 pairs on a hosted machine, an Intel Xeon
      Platinum 8370C. A line written took 1.01 to 1.04 of what it took,
      some 3 ns of 80; a record written by its number 1.07 to 1.19,
      some 3 to 9 ns of 47; a record read 0.98 to 1.14, of 31 ns. The
      rounds agree no nearer than that, which is what where the
      compiled code lies is worth. A file that does any work of its
      own takes more than this at every call, so whether a file may
      call back stays the runtime's to say, and a host's file is
      always taken to.
  - **The heap and the clock do not suspend it, and say that they do
    not call back.** Neither has a reason to run a program's
    procedures, and what one that did would do to the call that is
    running is not answered for; `IFortranHeap` and `FortranClock` say
    so to whoever writes one.
- **A feature is for what is set up once for a call from outside.**
  What a procedure gives back at every call of its own, an allocatable
  array, is the procedure's and is released in it.
- **What is written for a procedure is one shape, whichever it needs.**
  The method of the procedure's name asks, with the features as a
  constant, and is small enough to be compiled into its callers;
  `_NAME_scoped` enters a call scope, calls the core, and leaves the
  scope in a `finally`, and is marked never to be compiled into a
  caller; the core has no `try` and no argument more.

      public void NAME()
      {
          if (_context.NeedsCallScope(CallScopeFeatures.Arena | CallScopeFeatures.UnitDataTransfer, _region))
          {
              _NAME_scoped();
              return;
          }
          _NAME_core();
      }

  A procedure that needs none is one plain method. The frames a
  procedure takes are let go of by a wrapper of their own still:
  `docs/planned/runtime.md`, [*A call scope is to have the frames
  too*][].
- **Measured, it costs the reference sources' tests one part in a
  hundred.** The translated library's quick test families, 379, each
  alone, five rounds in turn in one job on a hosted machine: the
  translation with the following of data transfer, the unit's note of
  its statement and the one wrapper took 1.009 of the time of the one
  before them, and 1.016 with the local buffers all in the arena,
  where one build against itself gave 0.998. The three are not told
  apart by it, and it was taken before a call through an argument
  suspended the scope.
- **The method that enters a call scope is kept out of line, since the
  platform would compile it into every call.** The method of the
  procedure's name is compiled into each place the procedure is called
  from, and a small method with a `try` and a `finally` is compiled
  into its caller too, by the platform as it is now. Left to it, every
  call by name carried the entering and the leaving of a call scope,
  for a call that comes from outside once.
  - **Measured by the machine code compiled for one of the reference
    sources' test families**, every method compiled in full as it is
    first called: 405,932 bytes with the method left to the platform,
    295,018 with it kept out of line.
  - **Measured by the time of the test families**, on a hosted machine,
    each family alone and the two builds in turn. The quick families,
    379, in five rounds, took 0.985 of the time they took before, 0.993
    with the local buffers all in the arena and 0.984 with them all on
    the stack. Two short families alone, in 25 rounds, went from 0.130
    seconds to 0.110 and from 0.089 to 0.081: a short run is mostly
    compiling.
  - **How it was found**: the families had become slower by one to two
    parts in a hundred as a call through an argument began to suspend
    the scope, the short ones by up to a fifth, though they pass no
    procedure. The count of suspensions read where a procedure asks,
    and kept where a scope is entered and left, was compiled into every
    call by name. With the method out of line the short families take
    what they took before that, and two longer ones a fiftieth more.
  - **The other way was tried and left**: the two keepers told as a
    scope is suspended and resumed, so that a procedure asks one thing
    of each. It took the machine code down by 17,670 bytes more, and
    made a call to a host's method that does not call back five times
    as dear in `CallScopeSuspensionTrials`, where it is 1.28 now.
  What a call from outside costs through the one wrapper has no trial
  yet; `docs/planned/runtime.md`, [*A call scope is to have the frames
  too*][].

## At a `PAUSE` the context tells whoever listens, and the program goes on only where the answer is to

The statement once stopped a program until its operator had it continue, and
the language says no more of it than that: execution ceases, what follows
the word can be seen, and resuming is not the program's to do. Compilers
agree on nothing beyond that, `VARIANCES.md` has two of them. So the context
has an event, `Pausing`, with what the statement has after the word, the
program unit it is in and the library that unit is of, and whoever handles
it is the operator: the answer is to resume or to stop.

- **Nobody told, the program ends there**, by the exception `STOP` ends
  it with. A program that pauses cannot go on until something is done,
  and with nobody to do it the reference compiler's program ends too.
  Nothing waits, so a host is not held.
- **The exception says why, and who**: its `Reason` is that the program
  paused, where it is `STOP` or `CALL EXIT` otherwise, its `Text` has
  what the statement said, and its `Library` and `ProgramUnit` are
  those of the statement, for a `STOP` as for a `PAUSE`. Its code is zero, as the reference compiler's
  program ends with, which a host is not to take for a program that
  came to its end.
- **A context that uses the console asks at the keyboard where nobody
  is told**, in the reference compiler's words and on the error unit:
  the line typed has the program go on where it is `go`, and anything
  else ends it, the end of the input too.

`STOP` writes what follows it on the error unit, `STOP 7` or `STOP DONE`, and
ends the program: with the number where it has one, which a program run
on its own gives its system, and with zero otherwise. A `STOP` by itself
writes nothing. The exception has the characters as its `Text`.

A program that ends itself leaves its files as it wrote them: before the
exception is thrown, by `STOP`, by `EXIT` and at a `PAUSE` nobody has go
on, what the context's units hold of their files is written, as
`FortranIOContext.Flush()` writes it. The units stay connected, for a host
to see what the program had open, and are closed with the context. A file
that cannot be written does not keep the program from ending: whoever
closes the unit or disposes the context is told.

## What a program takes from its compiler's library, the context supplies

Procedures that the standard of 1977 does not define are called by the
reference sources and by most programs of their time: `EXIT`, `IARGC`,
`GETARG`, `GETENV`, `SYSTEM` and `FLUSH`, which no standard has taken up,
and `DATE_AND_TIME`, `CPU_TIME` and `SYSTEM_CLOCK`, which are the
language's own since Fortran 90, as `RANDOM_NUMBER` and `RANDOM_SEED` are.
A call of one of the first is written on the program's context, which has a
method for each. They are the context's because they are about the program
and not the library: its command line, and whether it may have the
operating system run a command, which it may not unless the host says so.
`EXIT` throws as `STOP` does. `FLUSH` has the file of a unit hand on what it
still holds, a buffer's or a snapshot's, and of every unit where it names
none, which the reference compiler takes and Intel's does not; a unit that
is not connected is left.

The language's own are `Fortran`'s, as its functions are, and each is given
the context whose clock or generator it reads: `CPU_TIME ( T )` is written
`CpuTime(_context, t)`. A unit may name them in an `INTRINSIC` statement,
and give their arguments by the names the standard gives them, `CALL
DATE_AND_TIME ( VALUES = V )`, leaving out what it does not want: each is
put in its place, and one left out before the last given is passed as no
address, which the method passes over. A procedure of the program that has
the name of any of these is the program's own and is called as any other.

`CPU_TIME` gives the seconds the processor has worked for the whole
process, in single or double precision. `SYSTEM_CLOCK` counts milliseconds,
a thousand to the second, back to nothing past the largest default integer,
as the reference compiler counts for a default integer: only the difference
between two counts says anything. Given variables of 64 bits it counts
nanoseconds, a thousand million to the second, on every system. The three of the time read the context's
clock, a `FortranClock`, which the context is given when it is made: the
date, the time of day, the zone and the counter from its `TimeProvider`,
and the processor's seconds from `GetCpuTime`, which no provider has. The
counter is the system's finest, so the milliseconds step by one on every
system, which the reference compiler does not on Windows:
`system-clock-step` in
[`VARIANCES.md`](../../VARIANCES.md#system-clock-step). A program asks the
clock a few times in a run, to seed its random numbers or to time a part of
itself, so what a read of it costs is no matter. A host gives other times
by a clock made over a `TimeProvider` of its own, or one that overrides
`GetCpuTime`.

`RANDOM_NUMBER` and `RANDOM_SEED` give for a seed the numbers the reference
compiler's library gives, bit for bit: the generator is xoshiro256**, a
seed is eight default integers put into its state as that library puts
them, and a real is made from the upper bits of a step, 24 of them for a
default real and 53 for double precision. Each context holds a generator of
its own, a `FortranRandom`, whose state is taken whole from the system's
entropy until the program puts a seed, so that two runs that put none
differ, as the reference compiler's do. An array given to `RANDOM_NUMBER`,
whole or a section, is written as loops that give each element its value in
turn, in the order the elements lie, which is the order that library draws
them in. An array given to `RANDOM_SEED` is passed with how many elements
it has, and so is a section of an array of one dimension that goes by
ones: one known to be too small for a seed is refused when translating,
as the reference compiler refuses it, and one found too small as the
program runs is refused with an `ArgumentException`, as one too short is
by every method of `Fortran`.

[*One caller at a time, and a pool of contexts*]: ../planned/runtime.md#one-caller-at-a-time-and-a-pool-of-contexts
[*Local buffers: what is not built*]: ../planned/memory.md#local-buffers-what-is-not-built
[*A call scope is to have the frames too*]: ../planned/runtime.md#a-call-scope-is-to-have-the-frames-too
[*A statement on a unit that has one not ended is refused, by a note that does not outlive the call scope it began in*]: input-output.md#a-statement-on-a-unit-that-has-one-not-ended-is-refused-by-a-note-that-does-not-outlive-the-call-scope-it-began-in
