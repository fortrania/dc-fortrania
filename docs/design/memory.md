# Memory

Where what a program holds lies: what is kept between calls, common blocks,
the working buffers of a call, the stack and the heap. One of the parts of
the design, which [`DESIGN.md`](../../DESIGN.md) lists.

## What a unit keeps between calls lies in a block of the instance, and is a pointer inside the method

Kept are the variables a unit declares `SAVE` or initializes with `DATA`,
the second because every compiler since has kept those and programs count on
it. Nothing is kept for its size alone. Each unit has one block of the program's memory
for them, handed out zeroed on the unit's first call, when the `DATA` values
are stored; a value of zero needs no storing, and a run of equal values is
one fill. A method that names a kept variable loads the block's address,
tests it, and declares a pointer into it for each one it names. From there
on a kept variable is written exactly as a dummy argument is, which is also
a pointer, so the rest of the emitter does not tell the two apart. The
memory is the program's, held by its context, and is freed when the context
is disposed; the garbage collector does not free it.

Measured from the declarations of the reference sources' main library:
329 of its 1,420 files keep state between calls, 105.8 MB in all, and the
support library 21.8 MB more. The 50 units that keep more than 4 KB hold
all but 0.2 MB of it, the kernel pool alone 27.6 MB, and only 0.7 MB
belongs to variables a `DATA` statement initializes. A megabyte here is a
million bytes.

## A common block is storage of the context, declared by each library and taken on its first use

`COMMON` is the one storage FORTRAN 77 has that every unit of a program
reaches: a block is shared by its name, and each unit lays it out with its
own variables, so that only the bytes are the same from one unit to the
next. Here a block is an object of the context, a `FortranCommonBlock`, that
the libraries naming it all hold, and the context is the program: two
contexts each have their own block of a name, which is what lets them run
side by side.

- **A unit lays a block out by itself.** Its variables follow one
  another in the order its `COMMON` statements give them, with nothing
  between, which is where the language puts them; a variable that
  `EQUIVALENCE` lays over one of them has its place there too, and may
  make the block longer at its end. Nothing is asked of the other
  units' variables: a unit that sees two numbers where another sees an
  array of four words reads the same bytes.
- **In a method a variable of a block is a pointer**, as one the unit
  keeps between calls is: the method asks the block's object for
  its address, `GetOrAllocate`, which takes the storage where the block
  has none yet, and declares a pointer for each variable it names. No
  such variable is kept in a local while the method runs, since any
  procedure it calls may change it.
- **A library declares its blocks when it is made, and says how many
  bytes its units take of each.** The class holds a field for every
  block its units name, set in its constructor from the context's
  `SharedMemory`. Nothing is taken then: the block notes the largest
  size declared.
- **The storage is taken the first time a procedure uses the block**, at
  the largest size declared by then, and is zero. So the libraries of a
  program, made one after another before anything runs, have all said
  their size before the block is given one. Storage that is taken never
  moves and never grows: an address into it is held by whatever method
  is running and by whatever was passed one.
- **After that a library that fits joins, and one that does not is
  refused.** A library made later that takes no more of the block than
  it has uses it; one that takes more is refused when it is made, with
  both sizes and both libraries in the message.
- **A block's name is known within its project.** The libraries of one
  project share the block of a name. Two projects that happen to use
  one name each have their own, as two libraries may each have a
  procedure of one name: in a collection of libraries by many hands,
  two that meet in a name by chance would otherwise write over each
  other, as they would in one FORTRAN program. A library declares a
  block by its own class, and the context says which block that is,
  which is where a wider or a narrower sharing can be said later.
- **A context knows a project by its assembly**, the one a library's
  class is in, and no name of a project is written into translated
  code: `DeclareCommonBlock<Core>("BLK", 12)`. A translation takes its
  project's name from the assembly it is built into, so the two were
  one already, and code that is compiled under another name needs no
  translating again. So a project is compiled into an assembly of its
  own: two compiled into one are one project to a context, with one
  block of a name and one region for two layouts.
- **Units that take different amounts of a named block are said when
  they are translated**, and the block is given the larger: the language
  has a named block the same size everywhere, and one of the units may
  be mistaken. Of blank common each unit may take what it likes.
- **`SAVE` of a block's name asks for what a block always has here**: it
  is kept for as long as its context lives.
- **A block data subprogram is the first values of its blocks, stored
  when a block's storage is taken.** It is no procedure and nothing
  calls it. For each block it has values for it becomes one method,
  static and given the block's address, which its library hands over
  as it declares the block, in the same call, and the block runs once,
  straight after its storage is taken and found zero.
  A method for each block, and not one for the unit, so that taking one
  block's storage does not take another's before its size is settled.
  A value of zero is not stored, and a block given zeros alone has no
  method.
- **It follows the rule of sizes.** A block has its first values from
  one block data subprogram: a second for the same block is refused
  when the project is translated, and by the block when a library
  brings one. One that comes for a block that has its storage would
  never be run, and is refused as a size that does not fit is. A second
  library of a class brings what the first brought and is given no say;
  it is known by its class, since two addresses of one method need not
  be equal.
- **The rest of a character variable that `DATA` gives a part of is
  blanks**, which is what the reference compiler has there; one given
  nothing is zeros, as all storage handed out is.

## What a method takes from the stack is not cleared

The class the translator writes carries `[SkipLocalsInit]`, which holds for
every method of every file of it, so a local array or character variable on
the stack is as FORTRAN has it: without a value until the program gives it
one. The reference compiler does not clear one either. A program that reads
a local it never set is wrong in FORTRAN as well, and gets whatever the
stack held, which may differ from one call to the next. What a unit keeps
between calls is not touched by this, and is still handed out zeroed.

## Where a method keeps its local buffers is the context's to say

The stack is the fastest place and needs a thread whose stack is deep
enough, some 90 KB for the reference sources beside what the just-in-time
compiler takes; a thread that was given a small one cannot run them. So a
context has a setting, and a method with arrays or character variables takes
them as one piece: from the stack, or from a place in an arena of native
memory the context holds, by a test on entry. A method with scalars alone
has nothing to choose, and scalars are ordinary locals whichever is chosen:
they are few bytes, and a local can live in a register where a place in the
arena cannot.

- **A place is fixed when a program is translated.** FORTRAN 77 has no
  recursion, so a procedure can start where the buffers of its deepest
  caller end. Nothing is taken or given back on a call and nothing is to
  be undone after an exception.
- **Each project has a region of its own**, laid out from that project's
  calls by name alone, so that a library is translated once and serves
  any program. The arena puts the regions one after another, a project's
  after those of every project that can call into it, and has room for
  all a call can reach before anything runs, since each project says what
  it reaches. A library asks for its region by its own class, whose
  assembly is the project, and names a class of each project it calls
  into.
- **A region is as large as the libraries made so far need.** Each library
  of a project asks, when it is made, for what its own procedures and
  those of the project's libraries it calls into need, however far down,
  and the region grows to the most any has asked for. Libraries that
  never call each other overlap, so a program that makes only one has the
  arena that one needs, and one that makes both has the larger, not the
  two together. A library is made on its first call, maybe while its
  caller runs; its caller asked for all of it already, and another
  project that calls in asked for the whole of the project, so it asks for
  nothing that is not there. Finer than a library it cannot be: a
  procedure's first call comes while others run, and to ask on every call
  would cost every call a test.
- **The arena is used in copies, opened one on top of another.** A call
  from outside, while nothing translated runs, opens the first. So a
  procedure that has buffers and a place is written as three methods: its
  entry, public and of its own name, asks whether a copy is open, the
  region saying `BufferSource.None` where none is, and calls the core, or
  calls it through `_NAME_scoped`, which has a copy pushed, calls, and
  has it popped in a `finally`; the core, `_NAME_core`, internal, takes
  the buffers and does the work, testing only for the stack. The copy is
  one of the features of a call scope, and the entry and `_NAME_scoped`
  are the same for whichever a procedure needs: `runtime.md`, [*A call
  from outside runs in a call scope, which a context enters for a
  procedure in one way*][]. A core calls the cores of the
  procedures of its project it calls that have one, since a copy is open
  while it runs, and everything else, the host, another project, a
  procedure of the project without buffers that may itself be the
  outermost call, calls the entry. A procedure reached through an argument,
  or from a host's method that was passed as one, may be entered while a
  chain of its library is still running, which no layout of one project
  can foresee: it is given a copy of its own, by its entry, which is
  told that the call scope is suspended. `runtime.md`, [*A call from
  outside runs in a call scope, which a context enters for a procedure
  in one way*][], has how.
  Every copy is laid out alike, and a procedure takes its
  buffers from the one open when it is entered. How deep the copies go has
  no limit of the context's, as a program built by the reference
  compiler has none: a count of calls says nothing of the stack left,
  which a host deep in its own calls has less of. Memory for a copy
  that cannot be had fails as an allocation does, and is caught; a
  stack that runs out ends the process, which the platform does not
  let a program catch, and a context whose calls were never ended is
  then used by no one.
- **Memory is never taken from under a procedure that runs.** A library
  that asks for more than the arena has, or that moves a region, changes
  the layout while procedures may be running in it, and some code that
  does so the translation cannot see: a host's writer or stream called
  during a `WRITE`, a routine written by hand. So each copy of a depth that
  is open is replaced by one laid out anew, the current one at once and
  one deeper down when its depth is open again, and the old one is kept,
  for the procedures that hold addresses into it, until its depth is
  closed, by the `finally` of the method that opened it. A pointer into the arena is never
  moved and never copied, since nothing knows where all of them are; a
  procedure entered after the change takes its buffers from the new copy,
  and those running finish in the old. It is all done when a library is
  made and when a copy opens or closes, and nothing of it on a call.
- **The setting has three values**, `LocalBufferPlacement`, of the type
  `BufferPlacement`: the stack
  for everything, the arena for everything, and between them the one a
  context has unless it is told otherwise, balanced, which is the stack
  for what is small and the arena for what is too large for it. What
  balanced comes to is the translation's: where it drew the line, 4,096
  bytes each, and a library translated for one place alone keeps to
  that. A context that asks for a mode a library was not translated for
  is refused when the library is made over it, and not at a call, so
  that the setting never means something else than it says.
  - **The stack for everything takes no part in the arena**, the large
    with the small, and is the host's to have the stack for: a
    translation reports each project's region, and what a call can
    reach of it is the most the stack is asked for beside what the
    just-in-time compiler takes. A procedure with a large buffer has a
    second test for it, on what the region says of the large ones,
    which does not change.
  - **Three words for what a program holds.** Local buffers are a
    call's, and placed by this setting. Saved state is a unit's, its
    `SAVE` and `DATA`, in a block of its own for each library. Context
    state is the program's, what its units share: files, the screen,
    common blocks. `GLOSSARY.md` has each.
- **What a unit does not keep is taken for a call, however large it
  is.** A unit's block holds what the program has it keep, `SAVE` and
  `DATA`, and nothing for its size: an array, a set that shares storage
  or a made character value of more than 4,096 bytes is too large for
  the stack, and lies in the arena unless the context chose the stack
  for everything, in a second piece after the procedure's first. So where a local lies is a
  matter of placement alone, and one that is not kept is treated as the
  others are: it has no value from the call before, and a call through
  a procedure argument has one of its own. Compilers that keep what is
  large, the reference compiler among them, are stricter with a program
  that comes back to a procedure still running, which FORTRAN 77
  forbids; here such a program finds its large arrays as it finds its
  small ones.
  - **A project that has such a buffer has its region in a context that
    chose the stack too**, and says so when its library is made. No call
    opens a copy for it there, the test on entry being the arena's, so
    the arena has a copy for the time none is open, which the outermost
    call uses, and a call through a procedure argument opens its own as
    ever. A project without such a buffer takes no part in the arena of
    a context on the stack, as before.
  - **A host's method that calls back into a library opens a copy for
    it**, on the stack as in the arena, now that a library may have
    something there in both.
  - **Sized on the reference sources**: 26 such buffers in the library,
    4 KB to 111 KB, take its region from 73 KB to 380 KB, and the test
    program's from 114 KB to 1.9 MB with the library's. What the units
    keep for good is all the program's own `SAVE`: *What a unit keeps
    between calls lies in a block of the instance, and is a pointer
    inside the method*, above, has how much.
  - **Measured** on the reference sources' test program, its families
    summed, against the translation before, turn about on the stack:
    484.2 s against 476.7 s, the mean of five runs each, 1.02 of it,
    where one run differs from the next by more. In the arena, one run
    each, 500.6 s against 474.5 s. Neither is a finding by the rule for
    one. Every family passes in both, and the values compared with the
    reference compiler's build are the same to the last bit.
  - **Opening a copy costs more on the stack than it did**, and what it
    costs in the arena: the copy is told to every project that has a
    place in it, which on the stack was none. `ArenaCopyTrials`: opening and closing a copy
    takes 1.5 to 1.7 times as long with one such project and 2.1 to 2.4
    times with three, some 20 ns, 31 ns and 46 ns at the least. It
    showed where a procedure passed as an argument did next to
    nothing, while a copy was opened for every call through one; a
    procedure that reads an ephemeris takes a thousand times that. A
    copy is opened now only for a procedure that has buffers in it.
    Opening and closing was made cheaper for it, for the arena too: a
    depth that has its copy is told so by one test, and only the
    regions that have a place are visited.
- **A procedure on a chain of calls that comes back to itself**, or called
  from one, has no place, and keeps its buffers on the stack in both
  modes, those too large for it as well, with a comment above them that
  names the chain the translator found. Each of its calls then has
  buffers of its own, which is what compilers that allow recursion give
  it, and its thread is to have the stack for them.
- **A unit that calls itself is refused when translating**, unless it
  is declared `RECURSIVE`: a call in a unit to the unit's own
  procedure, or to another of its entry points, is an error that names
  the line, as the reference compiler's is, and a build that translates
  fails with it. The analysis finds it as it settles what each name of
  the unit stands for. A unit reached again through others runs, and
  sees what the first call stored in what the unit keeps, as it does in
  the reference compiler's build, where kept state is static:
  `emitted-code.md`, [*A kept scalar is in a local while its method
  runs*][].
- **The arena is data and lies nowhere near a return address**, so an
  overrun there cannot turn a return aside as one on the stack can; what
  is lost is that the stack's own check stops the program, where an
  overrun in the arena spoils the next routine's buffer and shows as a
  wrong answer. A procedure's address is never kept in the arena.

It was measured before it was built, with the shapes written by hand in
`tools/trials`, `StackEntryTrials` for a method that does nothing and
`StackShapeTrials` for one that works, against a method that takes its
buffers from the stack and asks nothing:

| Shape | A method that does nothing | One that does some fifty nanoseconds of work |
|---|---|---|
| tests the setting, then takes from the stack | 11% to 35% slower | the same |
| tests the setting, then takes from the arena | 12% to 22% slower | the same, within 6% either way |
| asks nothing, takes from the arena | 11% to 21% faster | 4% to 5% faster |
| ten arrays as one piece and not ten | | the same |
| a scalar passed by its address, in the arena and not a local | | 8% slower |

- **The test on entry is lost in a method that works**, so one library
  that chooses when it runs costs nothing that was measured, provided
  only a method with arrays or character variables tests.
- **A scalar stays an ordinary local in either mode**: the arena was the
  slower place for it in every run.
- **A `stackalloc` costs by being in the method, not by where it stands.**
  The machine code for one at the top of a method and one inside a branch
  is the same but for the test: either way the method sets up a frame
  pointer and checks the stack's cookie on every return, which a method
  with no `stackalloc` does neither of, and a constant one larger than a
  few dozen bytes is taken by moving the stack pointer and not folded into
  the frame. That, with the test, is what the slowest shape on an empty
  method paid.

Telling the copies apart needs a third way, a call that opens a copy, and
where that test is made decides what it costs. Made on entry to every
method, the stack tested first, it cost little on the stack and some 0.5
to 1.4 ns a call in the arena, 8% to 30% of a method that does little:
whichever way the compiler lays out to run straight through is the cheap
one, and the other pays a second test. Made in an entry that only calls
from outside a running chain reach, with the core testing the stack alone,
as the methods are now written, it was measured against the test on every
method, `BufferSourceTrials`:

| A call of | On the stack | In the arena |
|---|---|---|
| a core that calls nothing, from inside the project | the same | 13% faster |
| a core that calls something, as translated ones do, from inside the project | 14% faster | 8% to 12% faster |
| its entry, compiled into the caller, from outside | the same for one that calls something; 10% slower, half a nanosecond, for one that calls nothing | the same for one that calls something; 13% faster for one that calls nothing |

A call from inside a project, which nearly all are, so costs what it did
before copies were opened, in both modes, and the two modes come within a
tenth of each other. The ratios move with what else the benchmark holds, as
the tool's `README.md` warns.

Two other shapes were measured and set aside. Working out the address in
the arena only in the branch that takes it, and not before the test, made
the arena some 9% faster and the stack as much slower; the stack, the
default, keeps the shorter way. Taking the `stackalloc` out of the method
altogether, a body given its buffers' address by an entry that tests, and
a method of its own taking them from the stack and calling the body from
there, was the same in the arena, 0.95 to 1.06, whether the entry was
compiled into its caller or called, and a fifth to three fifths slower on
the stack. A call costs more than the frame pointer and the cookie it saves
the body, so the `stackalloc` stays in the core, in its branch.

Two designs were set aside. Limits that split a method's buffers between
the stack and the heap as it runs cost a cut to compute and a choice per
buffer, for a gain over two modes that no one had asked for. Taking each
method's buffers from the heap on every call and giving them back on
return, as f2rust does for its large arrays, costs an allocation per call
and a release on every way out.

The test program of the reference sources, run with buffers on the stack
and in the arena, takes a thread's stack of 96 KB and not of 64 KB in
either; the deepest family touches 72 KB of stack with buffers on it and
44 KB without. [*Local buffers: what is not built*][], has
what is left.

## A call that needs buffers of its own takes a frame

A procedure has its one place in the arena because it runs once at a time.
One that may be running twice, since it calls itself or is come back to by
what it calls, has no place, and neither has what is called from such a
chain. For those the context has a second arena, `DynamicLayoutArena`,
`context.DynamicLayoutArena`: a stack, as the thread's is, that each call
takes a frame from as it is entered and sets back as it returns.

- **It is of blocks that never move.** Frames are taken one after another
  from a block of the context's heap, and a frame that does not fit what
  is left begins the next block. Translated code holds addresses into
  its buffers, so nothing that is in use may be moved to make room, as a
  list that grows moves what it holds; a file kept in memory is of
  blocks for the same reason. No frame lies in two blocks, so a procedure
  sees ordinary memory.
- **Blocks are powers of two, from 64 KB to 1 MB**, each twice the one
  before. A frame larger than the largest has a block of its own size,
  and is not made twice as large for a power of two.
- **A block nothing is in is given back at once, but for one** kept above
  the block in use. Without it a loop whose calls cross from one block
  into the next would take a block and give it back at every turn.
- **While no frame is taken the arena keeps its first block**, and one
  that was never used holds nothing. A library says what its calls are
  likely to need, and the first block is made that large, 1 MB at most;
  where a library that needs more joins one that needed less, nothing is
  taken or given back then, and the smaller first block is given back
  when nothing is in it, for the next to be made larger.
- **Nothing is asked of a host**: there is no call that trims, and no
  setting yet. The two sizes are constants until they have been tried.

**It was measured**, `DynamicLayoutArenaTrials`, a procedure three calls
deep with a buffer for each call, against the thread's stack:

| Buffer | The thread's stack | A frame | A frame, the arena told what its library needs | A block of the heap for each call |
|---|--:|--:|--:|--:|
| 8 KB | 35 ns | 1.1 to 1.3 times | 1.3 times | 17 to 19 times |
| 128 KB | 180 ns | 2.9 times | a quarter | 7 times |

A frame costs a nanosecond or three more than the stack for a call. A
block of the heap for each call, which is the safe way and the reference
compiler's for an array it learns the size of on entry, costs some 200
ns a call. A large buffer on the stack is the slow one: the stack has to
be touched page by page as it is taken, so three buffers of 128 KB cost
four times what three frames do. An arena that keeps only the smallest
block takes a second for those at every outermost call, which is the 2.9
times, and is what a library's word on its needs is for.

## A procedure that has no place takes a frame for what is too large for the stack

Its buffers that fit the stack keep it, each by itself, as they did; those
that do not are one frame, taken as the call begins. Three methods are
written for it, as for a procedure that has a place:

- **The entry**, by the procedure's name. In a context that chose the
  stack for everything it calls the core and no more. Where no frame is
  taken yet, this call is the first to take one, and it calls the core
  through the guard. Otherwise it notes where the arena stands, calls
  the core, and sets the arena back.
- **The core**, which takes the frame, or a piece of the stack in a
  context that chose the stack, and does the work. It has no exception
  handling.
- **The guard**, which calls the core and lets go of every frame however
  the call ends. So a `STOP` or a failure nine calls down leaves nothing
  taken, and no procedure between has a `try` and a `finally`: one call
  has, the one that found the arena empty.

A copy of the other arena that is closed, after a call through a
procedure argument, sets the arena of frames back to where it stood when
the copy was opened, so what a host's method caught inside such a call
is let go of there.

## A library says what its calls need

The translator knows the frame of each procedure that takes one, and the
library tells the context's arena their sizes when it is made, `Declare`.
The arena counts them by the power of two that holds each, which is all it
needs to add those of another library, and keeps room for what nine in ten
of them fit in, four calls deep, between 64 KB and 1 MB. Frames larger than
a block are set aside before the count, so one procedure that asks for 20 MB
among six that ask for a few kilobytes decides nothing; it has a block of
its own when it is called.

**Checked by chains of calls of every kind**, a test: procedures with a
place, procedures that call themselves or each other, one called from
such a chain, calls through a procedure argument that come back into a
procedure while it runs, and a unit with two entry points, 166 calls one
inside another. Each writes a number of its own over its buffers as it
begins and finds it there as it ends. It prints what the reference
compiler's program prints wherever the context keeps buffers, the
stack, the arenas or both, and after a `STOP` from deep inside it the
arena of frames is empty and the program runs again the same. A routine
four calls deep with 400 KB at each, which ran the stack out, runs.
[*The arena of frames: what is left*][].

## One call takes a page of the stack for its buffers and no more

A buffer of up to 4,096 bytes kept the stack, each by itself, and a
procedure with many such took the sum: two thousand arrays of 3 KB are 6 MB,
which no thread's stack has, and the reference compiler's build of such a
routine ends by a fault as the translation did. So a call has 4,096 bytes of
the stack for its buffers in all.

- **What has a size that is known** is given its part when translating,
  the smallest first: where a procedure has more than the page, it is
  its largest that go with those too large for the stack, to its place
  in the arena or into its frame, and none because of where it was
  declared. The language says nothing of where one local lies to
  another.
- **A buffer of a known size of 64 bytes or less is not counted**, a
  line of cache, and keeps the stack. It is what lies between a limit
  for the call and a limit for each buffer: at none the page is all a
  call takes, and the most a procedure of the reference toolkit takes
  with it is 5,024 bytes. One sized as the call begins is always
  counted: how many of them a call takes is not known before it runs.
- **A page and a half is the most a call takes, whatever its buffers
  are.** Those too small to count keep the stack for as long as all the
  buffers there are under 6,144 bytes together, and the rest of them go
  where the large ones go: a procedure with thousands of them would
  otherwise take the sum. What is left for the buffers sized as the
  call begins is no more than what is under that either.
- **What has a size the call works out** has what is left of the page,
  which the method counts down as it takes each: a local array sized by
  an argument that fits is on the stack, and the next that does not is
  a frame. Nothing records which was which: the stack gives its own
  back as the method returns, and the arena is set back to where it
  stood whatever was taken from it.
- **Both numbers are the translation's**, and what is left of the page
  is written into the code for the buffers sized as the call begins;
  the context says only where it keeps buffers.
- **A context chooses for the buffers sized as a call begins apart
  from the others**, `AutomaticBufferPlacement`, with the same three
  values and balanced unless it is told otherwise. The stack keeps all
  of them there and however large, as it was asked; the arenas has
  every one a frame whatever its size. It does not follow
  `LocalBufferPlacement`, so the stack for what has a known size and
  frames for what has not is to be had, which is what one of the
  reference compilers does, and a context that is to keep everything
  on the stack, or nothing but scalars, sets both. More kinds of
  buffer sized as a program runs come with the array language, a
  function's array for a result and what an expression of arrays is
  worked out in, and are this setting's.
- **What is left of the page does not know what the context chose for
  the others.** It is the translation's number, the page less the
  buffers of a known size that were counted, also where those are in
  the arena and took nothing of the stack: the array then has a little
  less of it than it could.
- **A context that chose the arenas for the buffers of a known size**
  has those that fit the stack of a procedure without a place in a
  frame too, which the region says, `SmallSource`.

## A translation says how much stack each procedure can take

The emitter counts what each method takes with `stackalloc` and which
procedures it calls, passes and calls through an argument; the translator
follows the calls, which form a graph without cycles since the language has
no recursion, and gives each procedure its deepest chain, in
`TranslationResult.StackUse`. A procedure passed as an argument is counted
where the procedure it reaches calls one it was passed, beneath the call
that passed it, and the figure is an upper bound because which argument is
called there is not told apart. Counting a passed procedure on top of the
caller's deepest call instead, the simpler bound, compounds through the
reference sources' searches, which pass their functions down several levels,
and came to 587 KB where this comes to 76 KB. The figures leave out the
just-in-time compiler's own frames, which come on top. The same result lists
each variable `EQUIVALENCE` puts off its type's alignment, and each call
that passes a 4-byte number where the procedure takes an 8-byte one, for
`docs/rules/portability.md`, *Alignment*. The tool that translates the
reference sources writes all three beside the translation. Over N0067,
counting only what the translation takes itself:

- The main library's deepest procedures are the geometry finders,
  `GFPOSC`, `GFSNTC` and `GFSUBC`, at some 76 KB and 53 calls deep; the
  everyday entry points take 55 to 70 KB, and time conversion about 6 KB.
- What makes the deepest chains deep is the main library's dynamic frames,
  whose routines come in copies, `ZZSPKEZ0` and `ZZSPKEZ1` among them,
  that stand in for recursion.
- No procedure is reached again beneath itself, no variable lies off its
  alignment, and no call passes a 4-byte number where an 8-byte one is
  taken.

## A context's memory comes from one heap

Two kinds of a context's memory never move: the state blocks, what
program units keep between calls, and the copies of the local buffers, a
`StaticLayoutArena`'s. Both come from the context's `FortranHeapContext`,
`context.Heap`, the first by its `AllocateSavedState`, which takes it from an `IFortranHeap` that contexts may
share. The names follow the rule of input and output: the plain one is
shared and safe for several threads, and the one that ends in `Context` is
one context's, serves one caller at a time and takes no lock.

- **What stays as long as the context does is carved from blocks.** A
  program unit's state is taken once and never given back, so the pieces
  are cut one after another from blocks of 64 KB, each zero, and a
  context of a thousand units takes a few blocks from the heap where it
  took a thousand. A piece larger than a quarter of such a block is a
  block of its own. What is left at the end of a block is left. A block
  that is carved holds pieces of one use, so each use has a run of them
  of its own, and the heap, told the use with every block, can give each
  its own kind of memory.
- **What is large, or given back early, is a block of the heap's by
  itself.** A copy of the arena is both: it is replaced when a library
  that needs more is made, and the old one freed when the call that may
  be using it has returned.
- **A block never moves**, so an address into it is good until it is
  freed with nothing held to keep it in place.
- **A block that is to be zero is asked of the system as zero, and not
  written over.** A unit's state is zero when it is handed out, and a
  large program has units whose state is a table of hundreds of
  megabytes of which a run touches a few pages. Memory the system gives
  as zero costs nothing until a page of it is touched; memory written
  over is paid for whole, in time and in what the process holds, by
  every context at the unit's first call. The system has zero memory and
  memory at an alignment and not both at once, so the native heap takes
  a block with room before it and keeps there the address to give back.
  A heap a host derives is asked for the same. Measured once: a table
  of 64 MB of which sixteen pages are touched took a fiftieth of the
  time it took written over, and a block of 64 KB written whole, which
  gains nothing from being zero already, took the same.
- **It is counted by what it is for.** `GetBytes` says what is handed out
  as saved state and as local buffers, and `ReservedBytes` what is
  taken from the heap, blocks whole. `StaticLayoutArena.Bytes` says what
  one copy of the arena takes.
- **What the runtime asks of a heap is one call, `IFortranHeap.Rent`**,
  which gives a block that gives itself back, `IFortranHeapBlock`: an
  address, a length, a way to make it longer, and `Dispose`. A context, a
  `FortranIO` and a provider of files in memory are given the interface
  and call nothing else of a heap, so a heap that is a host's own from
  the ground up implements those two and derives from nothing. It was
  not so at first: the runtime called a heap's own two calls for a bare
  block where it kept count of the blocks itself, a context's and a
  file's, which only a heap derived from the runtime's class
  could serve, and which let what a heap is made of show in three of its
  callers.
- **A block is asked where it is once.** Whoever holds a block takes its
  address when it is rented or made longer, and keeps it: a context the
  address of the block it carves, a file in blocks an array of its
  pieces' addresses, a file in one block the block with its address as
  one object a reader takes whole. So nothing that reads or writes calls
  through the interface, and a record is read as it was. Measured,
  three runs of each against the runtime before, interleaved, each a
  ratio to a baseline the change does not touch: reading a file in
  pieces 1.03 where it was 1.06 and 1.07, reading one in a block 0.85
  where it was 0.91, writing one 0.92 where it was 0.93 to 0.99, and
  touching and running over a context's state the same. What it costs
  is where blocks are taken: making a context's memory and carving 256
  units of it read 0.25 to 0.26 of taking a block of the system's for
  each, where it read 0.20 to 0.25, some ten nanoseconds a unit, once,
  for the object a block now is and a use that is looked up.
- **A heap is told what the memory is for**, `FortranHeapUsage`, with
  every block and again when it is given back: saved state, local
  buffers, what is held of a file, common blocks, the frames of calls,
  an allocatable array, or what the kernel packs a large product of
  matrices into. One that keeps the memory of each use apart, pinned
  arrays for one and the system's for another, chooses by it and finds
  by it where a block goes back.
- **A `FortranHeap` is a heap that only says where the bytes come
  from**, and has two calls to derive, one to take a bare block and one
  to give it back; `Rent` and the block are made of those for it.
  `FortranHeap.Native` is the system's own. One deriving from it gives
  memory that never moves, which is all that is asked of it.
- **Taking a bare block and giving one back are a heap's own to do, and
  nobody's to call**, the runtime no more than a host. They are what a
  heap is derived to give; whoever
  wants memory takes a block that gives itself back, `Rent`, and
  disposes it. A block given back by hand can be given back twice, to
  another heap, or with a length that is not its own, and a handle that
  is disposed can be none of those. It is the platform's own shape for
  this, a handle whose release only the handle may call. Since a heap
  cannot then ask another heap for a block as a caller would, one is put
  around another by deriving from `DelegatingFortranHeap`, as a file and
  a provider are. A block made longer is not handed on by it but taken,
  copied and given back by the heap's own two calls, so that a heap that
  counts or keeps blocks sees every one by overriding those two.
- **A block is given back with its length.** Whoever holds a block knows
  how long it is, so a heap keeps no record of every block to find it
  out, and one that hands blocks out again can sort them by it.
- **Who tells the collector of memory it does not count is who holds
  it, and only where a finalizer gives it back.** The collector counts
  its own memory. Told of other memory, it comes sooner, which is worth
  something where an object it has to come to holds that memory: a file
  kept in memory, dropped with its provider. Memory given back when its
  holder is disposed is told to nobody, a context's blocks and a
  snapshot of a disk file: the collector could do nothing about it and
  would only run the more often. So the heap is not the one to tell, not
  knowing how its blocks go back; it says whose the memory is,
  `IsManaged`, and the holder tells of what is not the collector's.
- **Disposing the context gives everything back at once**, the blocks
  it carves and those taken by themselves. Dropped without that, a context keeps its native memory until
  the process ends, as before.
- **Memory that lives by itself is a `FortranHeapBlock`**, which
  `heap.Rent` gives: the address, the length and the heap, given back to
  it when the block is disposed, once however often that is called. A
  bare address has to be carried with its heap and freed by hand, which
  is right for the thousands of pieces a context carves and wrong for a
  file's memory, held by whoever has the file. The block carries its
  length to the heap that takes it back, which a heap that keeps blocks
  to hand out again needs and an address alone does not say; and it can
  be told to clear itself first, `ClearsOnDispose`, so that what it held
  is not handed to the next taker. A snapshot of a disk file is one.
- **A block can be made longer**, `Resize`, which a heap does where the
  block lies if it can and by moving it if it cannot, `Reallocate`. It
  is the one thing that moves a block, and whoever holds the block sees
  to it that nobody is reading when it does.

Taking the state of 256 program units, 16 to 2048 bytes each, writing a
byte of each and giving it all back is a context's whole life as far as
its memory goes. Carved from blocks it took 0.23 to 0.27 of the time a
block of the system's for each unit took, three runs. None of it is on a
computation path.

A unit's state is aligned to 16 bytes as the system's blocks were, and
now lies beside its neighbours' where it lay wherever the system put it.
`StateLayoutTrials` has what that does to a program's speed, the same
code over the two layouts:

- **Small states touched in turn, as calls from one routine to the next
  do, take 0.86 of the time** where they are carved, and tables run over
  in pairs take the same.
- **Sizes in a regular order decide the outcome.** With sizes that came
  round a little under a page, the carved states were touched at
  addresses a page apart less a few bytes and took 1.28 of the time. It
  is the addresses and not the heap: states laid one after another lie
  as their sizes have it.

[*A kept scalar is in a local while its method runs*]: emitted-code.md#a-kept-scalar-is-in-a-local-while-its-method-runs
[*Local buffers: what is not built*]: ../planned/memory.md#local-buffers-what-is-not-built
[*The arena of frames: what is left*]: ../planned/memory.md#the-arena-of-frames-what-is-left
[*A call from outside runs in a call scope, which a context enters for a procedure in one way*]: runtime.md#a-call-from-outside-runs-in-a-call-scope-which-a-context-enters-for-a-procedure-in-one-way
