# Memory: what is planned

Saved state, the heap, common blocks, the arena of frames, local buffers,
and storage of two gigabytes or more. One of the parts of what is planned,
which [`PLANNED.md`](../../PLANNED.md) lists; what is built of the same is
in [`docs/design`](../design).

## Saved state is placed at translation and loaded at run time

Measured from the declarations of the main library: 329 of its 1,420 files
keep state between calls, 105.8 MB in all, and the support library 21.8 MB
more. The 50 units that keep more than 4 KB hold all but 0.2 MB of it,
the kernel pool alone 27.6 MB, and only 0.7 MB belongs to variables a
`DATA` statement initializes. A megabyte here is a million bytes. A program
that converts times and nothing else should not pay for the rest, so state
is not all allocated with the instance.

Two decisions are kept apart, because the second cannot undo the first.
Of them the emitter so far has one placement, *Lazy*, and one loading, on
the first call; the design describes it. The shared block, the choice
between placements and every choice at run time are still to be built.

**Placement, by the translator.** A unit's state is either part of one block
shared by all such units, which exists as long as the instance does and is
reached at a fixed offset with no test, or a block of its own behind a
pointer, which the unit's routines test on entry. An option of the
translator chooses:

- *Auto*, the default: shared below a size, 4 KB unless told otherwise, and
  separate from there up.
- *Eager*: all shared. No routine tests anything, and all the memory comes
  with the instance.
- *Lazy*: all separate.

The translator's project file can also name single units to place one way
or the other, whatever the mode.

**Loading, at run time.** A separate block is allocated on the first call
that needs it, or with the instance; the translated library carries its
default and the program that creates an instance may override it, for all
such blocks or for named ones. This reaches only what the translator placed
separately: a unit in the shared block cannot be deferred afterwards, which
is why placement is the translator's to decide and not the runtime's.

The values of `DATA` statements are written when the block they belong to
is created.

**Memory is zeroed unless asked otherwise.** FORTRAN leaves a saved variable
undefined until it is given a value, so a conforming program never reads
what the allocation left there, and memory that is not zeroed is faster to
get when blocks are reused, as they are when instances come and go. But the
reference build keeps saved variables in storage the system zeroes, so
nothing has ever shown that the sources do not lean on it. Unzeroed memory
is therefore an option and not the default, and it is to be offered only
after the regression tests give the same results with the memory filled
with zeros and with each of two other patterns; filling with a pattern stays
available as a third choice for that purpose. Local variables differ: the
reference build already leaves them unset on every call, so local arrays are
not zeroed.

Where the memory comes from is the context's, under *A context's native
memory comes from one heap*.

What an allocated and untouched block costs, and what the test on entry
costs, were to be measured before the defaults are fixed, and are for
Windows: *Measurements still to make*, *Saved state*, has the answers and
what is left.

## A context's native memory comes from one heap

The heap is built for native memory, [*A context's memory
comes from one heap*][]: `FortranHeapContext`, which `StateMemory` and
`StaticLayoutArena` take their memory from, and the shared `FortranHeap` behind
it. Left of what was decided:

- **Two more places for a heap to take memory from**, each a class
  derived from `FortranHeap`:
  - *The pinned object heap*, `GC.AllocateArray<byte>(length, pinned:
    true)`: managed, so a context that is never disposed is collected with
    its memory, and counted with the rest of the managed heap. It comes
    back only when the collector next collects generation 2, aligns its
    data to 8 bytes, so a larger alignment is had by offsetting into it,
    and is zero unless `AllocateUninitializedArray` takes it. The heap
    holds the array for as long as an address into it may be used.
  - *A pool of blocks*, shared between contexts in a few sizes as
    `ArrayPool` buckets arrays: a context disposed gives its blocks back
    and the next takes them, so that contexts made and dropped per request,
    transient or scoped, cost no allocation once the pool is warm. A block
    taken again is cleared, where one new from the system often comes
    zero. Not `ArrayPool<byte>.Shared`, whose arrays are not pinned and
    would have to be pinned for a context's whole life, which fragments
    the heap they lie in. The summaries give each unit's state and each
    project's arena, so the sizes are chosen from what translations hold.
    It belongs to the hosting package, with the pool of contexts above,
    which spares a context its kernels where this spares it its memory.

  So where memory comes from and whether it is pooled are two questions,
  native or pinned, pooled or not. The pool is a heap put around another,
  `new PooledHeap(FortranHeap.Native)`, derived from
  `DelegatingFortranHeap` as `CopyOnWrite` is put over any provider, and
  not a class for each place. Pooling pays most over pinned
  memory, where each new array is the collector's work and a piece of the
  pinned heap; over native memory it spares the clearing and the system's
  calls. A pinned heap gives an array back by its address, so it keeps a
  table from the one to the other, which a pool keyed by size has anyway.
- **A heap with a budget**, put around another as the pool is, which a
  host can write today on `DelegatingFortranHeap`: it counts
  what it hands out and refuses what would go past a number of bytes. A
  context given one has that much and no more; several given the same one
  share it, a tenant's, and each given its own has its own. A budget is
  kept by a wrapper and not by a policy of the heap's, by the context's tag
  say, because no memory is shared between contexts: there is no file two
  contexts meet at, which is what makes `FortranIO` a policy, and a count
  kept by tag would be a table the heap holds and has to know when to
  forget. A tag still chooses, where a context is made: the hosting
  package's factory gives each the wrapper its tag says.
  - *What a refusal throws.* `OutOfMemoryException` stays what the system
    throws when it has none. A budget throws
    `InsufficientMemoryException`, which is derived from it and is what
    `MemoryFailPoint` throws when a check before taking memory fails:
    nothing was taken and the process is whole. Code that catches the one
    catches the other, and a host tells them apart. It is sealed, so a
    refusal that carries the budget's numbers, asked, allowed and held, is
    an exception of the runtime's own derived from `OutOfMemoryException`,
    made only if a host needs them.
  - *What a refusal leaves.* FORTRAN 77 asks for no memory itself: it is
    taken at a unit's first use and for a copy of the arena, and a refusal
    there throws to the host, which is the error termination a FORTRAN
    program would have. A unit whose state was being carved when it came is
    left half made, so the context is taken as finished and is disposed.
    Which of its state a refusal can leave half made is settled when the
    wrapper is built.
- **Which memory each use takes**, said by `FortranHeapOptions` and fixed
  when the heap is made: the state units keep from pinned memory, say, and
  the arena's copies from native. What it needs of the heap's calls is
  built: a heap is told the use with every block, a context keeps a run
  of blocks for each use, and the runtime asks a heap through
  `IFortranHeap`, [*A context's memory comes from one heap*][].
  Left: the options, and a heap that chooses by them.
- **Where a heap's memory lives**, beside where it comes from: the
  processor's memory, as every heap is today; a device's beside it; or
  memory other images of a coarray reach. A direction, not planned yet;
  each comes with what needs it.
  - *A device's memory*, for a graphics processor that keeps a
    program's arrays between calls, which is what makes one pay:
    the kernel's [`optimization.md`, *A device beside the
    processor*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/optimization.md#a-device-beside-the-processor-far-off).
    The generated code reads memory by its address, so the simplest is
    memory both sides reach by one address, which the device's driver
    moves to where it is used, as CUDA's managed memory is; nvfortran,
    with `-stdpar=gpu`, keeps a program's allocatable arrays so to run
    its `DO CONCURRENT` loops on a graphics processor without the
    program saying where any of it lies. The other is a copy on each
    side and a record of which is current, faster where it is done well,
    and a question of keeping the two the same that would be the heap's.
  - *Memory other images reach*, for coarrays: a heap that lays out the
    same coarray at the same place in every image, so that another
    image's element is that image's base and an offset, with nothing
    looked up, as the libraries of one-sided communication call a
    symmetric heap. A heap's layout is fixed already, by the summaries;
    [`ROADMAP.md`](../../ROADMAP.md) has the transports.
  - *Memory that never moves is what both ask*: a network card writes
    into memory only where it is pinned and registered with it, and a
    device's managed memory is the system's own. Native memory, which
    every heap here hands out, is that already; managed memory would
    have to be copied or pinned for a context's whole life.
- **Which is the default is measured** when there is more than one: a
  block taken and given back, and a context made, used and disposed, over
  each kind.
- **The buffers of input and output** are managed arrays of the context's
  still, a record's, a line's and what is read ahead for a unit. They are
  to be the heap's, and counted as a use of their own, when a store hands
  out its bytes in place of a copy and there is something to gain by it.
- **What `ALLOCATE` takes** is built for the allocatable array of a
  routine, with `STAT=` and the reference compiler's numbers:
  [*An allocatable array of a routine is an address, a record of it, and
  its bounds as variables*][]. Left: `ERRMSG=`, from Fortran 2003, a
  message beside the status; and what an assignment makes larger, from
  Fortran 2003 too, which takes no `STAT=`, so that a failure there
  always ends the program.
- **A block of address space kept, and filled as it is needed**, for a
  file in one block that is to be very large: the operating system is
  asked for the addresses of the largest the file may become and for
  memory only as the file grows into them. Such a block never moves, so
  nothing is copied and nothing is kept for a reader. It needs the
  system's own calls for memory, one way on Windows and another
  elsewhere, as the pages that cannot be touched around the arena do,
  `TODO.md`.
- **Pieces that are not there until they are written**, for a file
  written far from its start, a record by a large number first: today a
  write takes every piece before the one it lands in. A piece never
  written would read as zeros and take nothing.
- **What a program's speed makes of state that lies together.** A unit's
  state is carved beside its neighbours' where each was a block of the
  system's wherever that put it. It is to be measured on the reference
  sources' tests when they next run against a package with it.

An earlier library for translated C, outside this repository, had a heap
of this kind and more besides: the allocators of COM, a block made
larger, a call when one is freed. What is built is the part of it a
FORTRAN 77 program needs. Taken from it: a block that knows its heap and
gives itself back, and that it may be cleared when it does. Left behind:
every block looked up by its address in a table of the heap's, which a
block that carries its heap has no need of, and where the memory comes
from chosen call by call, which is here the heap's own to say.

## Common blocks: what is left

[*A common block is storage of the context, declared by each
library and taken on its first use*][], has what is built: `COMMON` for the
libraries of one project. A procedure of a module that names a common
block is refused until the variables of a module are built, both being
storage of the context's that a container holds. Left, in the order it
is to be built:

1. **The library that holds a block's `BLOCK DATA` is made with those
   that name the block.** `BLOCK DATA` is built, the design has it,
   and a library's own blocks have their first values from its own
   block data. Where the block data is in another library of the
   project, that library has to be made before the block is used, and
   nothing makes it: a library is made on those it calls into, and
   nothing calls a block data subprogram. A linker leaves one out the
   same way unless it is told to take it. A library that names a block
   is to be made on the library that holds its block data, which wants
   the blocks a unit names in its summary, as the next step does. A
   `DATA` statement for a variable of a block in any other unit, which
   the language forbids and compilers take, stays refused until a
   source has one.
2. **A block across projects.** A project that references another and
   names a block that one names is to share it, as a main program
   shares the blocks of the library it is built on: the name of a block
   is then found as the name of a procedure is, in the project and in
   those it references. The sizes are in each project's summary, and a
   library is given the block with the largest of them. Where a project
   references two that each have a block of one name and do not
   reference each other, and names the block itself, the three are one
   block in FORTRAN and the translator cannot know that it is meant:
   refused, until the settings say.
3. **A group, said by the settings or by the host.** Which libraries
   share the block of a name is to be something that can be said:
   libraries A and B one block and C and D another of the same name,
   under a program that uses all four; a block shared by every library
   of the context, as FORTRAN has it; a block kept to one library. A
   library declares a block under its project and the context says
   which block that is, so a policy there needs no library translated
   again. The same lookup is what a coarray needs, an image's own copy
   of a name and another image's by its number: `ROADMAP.md` has
   coarrays, and the class that holds the blocks is named for both,
   `FortranSharedMemoryContext`, with a counterpart shared by a group of
   contexts to come then.
4. **A host that reads and sets a block**, as libraries configured
   through `COMMON` want: the block by its name as a span of bytes, and
   a size reserved for it before the libraries are made, which also
   settles an order of making that would otherwise be refused.

To be measured before it is decided:

- **Whether a block's variables are put on multiples of their sizes.**
  The language puts each straight after the one before, and that is
  what is built. The reference compiler puts a number on a multiple of
  its size unless told not to, and warns; what the second compiler does
  by default is to be looked at too. Three things decide it: how many
  blocks of the libraries translated have a variable off its alignment,
  which the translation already reports; what reading one costs on x64
  and on ARM64, by a benchmark; and which sources lay one block out two
  ways, since those need the language's places. Whichever is the
  default, the other is to be a setting of the source: `VARIANCES.md`
  has the row.

Not planned until something needs it:

- **A block that grows where it lies**, by address space reserved for
  it beforehand and taken a page at a time, which would take away the
  refusal of a library that comes late and takes more. It costs a page
  or more for each block and code for each platform below the heap.
- **A variable of a block kept in a local while a method runs**, as a
  kept scalar is, where the calls of the program show that nothing the
  method calls reaches the block. To be measured first.

## The arena of frames: what is left

Built: the arena, and the translator writing for it: [*A
call that needs buffers of its own takes a frame*][]. Left:

- **The arena of frames is not told of the frames taken only where the
  context keeps nothing on the stack**, those of the buffers that fit
  the stack of a procedure without a place: what it keeps while empty
  is sized for the others.
- **A statement function's few bytes for a value on its way keep the
  stack** in every context.
- **The page, the 64 bytes and the page and a half are constants of the
  translator**, and are to be tried at other values when settings are: the reference
  toolkit translated again says how many of its procedures they move a
  buffer of. Settings of the context for them were weighed and left:
  the buffers of a known size are divided when translating, and one
  rule for both kinds is worth more.

- **Not built unless a measurement asks for it**: a procedure that may
  run twice keeping its place in the arena for the first call and a
  frame for the calls inside it. The test of whether it is running
  costs what the frame does.
- **A heap that keeps blocks ready**, under the context and unknown to
  it, so that a block given back is not the system's to take and give
  again, and contexts that take turns share what is warm. With it the
  arena could keep nothing while empty. It serves the copies of the
  other arena and the buffers of files as well.
- **Settings**, when the rest has settled: the two sizes, what is held
  while empty, and a way to have a context take less memory ahead of
  need where memory is short: smaller blocks, a slower growth, nothing
  held while empty.
- **How blocks grow, measured before it is changed.** A block is a
  power of two and twice the one before, up to 1 MB. What that leaves
  unused is bounded already: past 1 MB blocks no longer double, so no
  more than a block is unused however deep the calls go; a library's
  word on its frames sizes the first block for the calls it is likely
  to have; and what is unused of a block is asked of the system and not
  touched, so it is no memory in use. Three programs set against the
  reference compiler and Intel's, with arrays of 0.4, 2 and 64 MB in
  use at the deepest call, took what theirs took over what the platform
  takes to start, some 20 MB in use and 5.5 MB asked for: 63.7 MB more
  asked for from the smallest to the largest, in all three, and half a
  megabyte more than theirs in the middle one, which is the rounding.
  If a context is ever seen to hold much more than it uses, what the
  allocators in wide use do is the next step: sizes in four steps to a
  doubling, 64, 80, 96, 112, 128 KB, which leaves a fifth unused at
  most where a power of two leaves half, and growth by half again in
  place of twice. The ratio near 1.6 that growing arrays are given is
  for one block that is taken anew and copied, so that what was given
  back can be taken again; nothing here is given back as it grows.
  First to be added: the bytes in use beside the bytes held, among
  what a context counts, over a real run.
- **In a checked build**, a frame let go of filled with a pattern, and
  a value between frames that a procedure which wrote past its buffer
  has changed by the time it returns.
- **One piece of code for what the three share was looked for and is
  not to be written.** This arena, the copies of the other and a file
  kept in memory are each blocks of the heap that never move, with a
  list of where they are. What the list is counted by differs in each,
  the place on a stack of calls, the depth of calls through procedure
  arguments, the position of a byte, and the rest follows from that:
  whether a block's size is kept or worked out, whether the list gets
  shorter or has gaps, and whether it is read while it grows. What is
  left to share is a list of addresses, and each would keep its own
  rules around it.

## Local buffers: what is not built

[*Where a method keeps its local buffers is the context's to
say*][], has what is built: a context chooses the stack or its arena, each
method with arrays or character variables takes them as one piece from
one or the other by a test on entry, each project has a region laid out
from its own calls, and a call through a procedure argument runs in a
copy of the arena of its own. Left to do:

- **A translation fixed to one mode**, stack only or arena only, a setting
  of the translator's that writes each procedure as one method with no
  test, no entry and no opener, and registers its project for that mode.
  The context already refuses a library translated for the other mode
  than it asks for; nothing yet makes such a library, the translator
  writing `BufferPlacement.Balanced` always. Since cores, a call inside a
  project makes one test, so what fixing saves is that test, under a
  nanosecond on a method that does nothing and nothing measured on one that
  works. Measured again since: a method that takes 64 bytes from the
  arena with no test takes 0.8 of what one that takes them from the stack
  with no test does, and the test costs a tenth on top of the stack's; a
  few nanoseconds a call, on methods that take buffers, and not tried on
  a whole run. Fixed to the stack, the gain is mostly code that is simpler to
  read and to set beside the FORTRAN: no region, the buffers taken one by
  one as before the pass. Fixed to the arena, a method would also have no
  `stackalloc`, and so no frame pointer or stack cookie, which measured
  fastest of all on a method that does nothing. The core against a method
  with no test is to be measured again before either is built.
- **A library's own default mode**, a setting of the translator's that
  makes a library prefer the arena where its context asks for neither,
  instead of the stack that is everyone's default now. To be settled
  first: which preference wins when a context holds libraries that
  prefer different modes. Not needed for speed so far: SPICE's quick test
  families, run three times in each mode turn about, summed to 520–541 s
  on the stack and 488–570 s in the arena, the same within their spread.
  The stack stays the default for the check .NET makes on it, which an
  overrun of a buffer in the arena does not have.
- **The three modes for where a unit's local buffers lie are built**,
  as the context's setting: [*Where a method keeps its
  local buffers is the context's to say*][]. Left of it:
  - **Whether 4,096 bytes is the line to draw** between what is small
    and what is too large for the stack, and whether a translation is
    to be told another.
  - **A call through a procedure argument where nothing is in the
    arena** still opens and closes a copy, some 20 ns, since a
    translation serves every mode; the item above, *A translation fixed
    to one mode*, would leave it out.
  - **An arena that grows**, one address moved on entry and put back on
    return, in place of fixed places and copies: a call through a
    procedure argument would then cost nothing more, every call a
    little, and an exception would have something to undo. A
    `RECURSIVE` subroutine is served without it, its buffers on the
    stack and what is too large a frame each call takes; a size known
    only when running is served by frames as well. Whether an arena
    that grows serves both better, and FORTRAN 77 too, is to be
    measured.
- **What a statement function takes** stays on the stack in both modes, a
  few bytes for a value on its way.
- **A procedure the host passes** reaches translated code through no
  forwarder, so the managed layer is to open and close a copy of the
  arena for it, `Push` and `Pop`, as a forwarder does.
- **The page that cannot be touched at each end of a copy of the arena**, and under
  the setting that clears or fills every local a known value after each
  method's buffers, checked when the method returns; `TODO.md` has both.
- **Guard bytes between regions** in a debug build of the runtime,
  checked as a copy is closed, against a mistake in the layout that would
  let one routine overwrite another's buffers with nothing to see.
- **A routine called again while it runs**, below.

**A routine called again while it runs is treated as the reference
compiler treats it.** FORTRAN 77 does not allow a procedure to call
itself by any way round, and leaves that to the program: a compiler need
not find it. The reference compiler does three things, tried with it, and
a translation is to do the same three. A subroutine declared `RECURSIVE`
is none of this: it may call itself, and is built,
[*Small forms of later Fortran are taken where they are simple and
change nothing*][].

- **A unit that calls itself is refused when translating**, unless it is
  a subroutine declared `RECURSIVE`. A call in a
  unit to the unit's own procedure, or to another of its entry points, is
  an error that names the line, as the reference compiler's is; a build
  that translates fails with it. Built: the analysis finds it as it
  settles what each name of the unit stands for.
- **A unit reached again through others runs.** It sees what the first
  call stored in what the unit keeps, as it does in the reference
  compiler's build, where kept state is static. Built: [*A
  kept scalar is in a local while its method runs*][].
- **A setting has such a unit throw**, as the reference compiler's
  `-fcheck=recursion` has it stop, for finding such a call in a program
  thought to have none. Off unless asked for, since it refuses what the
  reference compiler's build runs. Not built.

What the setting writes: a flag of the instance for the unit, tested and
set where a method of the unit starts and cleared before every return.

- **Only where it can happen.** The translator already tells which units
  a call can come back into, for the locals: those on a chain of calls
  that returns to them, and those that can be running while a procedure
  passed as an argument is called. Only those carry the flag, so a
  project with neither is written the same with the setting as without.
- **A flag an exception left set matches nothing.** The boundary numbers
  each outermost call into a library, the flag holds that number and not
  a yes, and a method compares it with the number of the call it is in;
  so no method needs a `try` and a `finally` for it.

    if (_running_SEARCH == _context.CallNumber)
    {
        throw new FortranRecursionException("SEARCH");
    }

    _running_SEARCH = _context.CallNumber;

Not decided: whether a chain of calls the translator can prove returns to
a unit is also reported when translating, as a warning that names the
chain. It would cost a translation nothing as it runs, and is more than
the reference compiler can say, which sees one file at a time.

**Where the memory comes from** is under *A context's native memory comes
from one heap*, which takes the place of an earlier plan here, an
allocator in two layers. A block is asked for zeroed or not, what a unit
keeps zeroed and local buffers not; nothing is given back before the
context is disposed; and a pool shared between contexts belongs to the
hosting package. One thing of the earlier plan is kept for that pool: its
settings are one object that is never changed, only replaced whole, and
each taking and each giving back reads it once, so that changing them as
the program runs takes no lock, and a block taken under the old settings
is given back rightly under the new.

## Storage of two gigabytes or more in a program unit

Refused today, with an error that names the line: "kept variables of two
gigabytes or more in one program unit". The limit is the translator's
own and not the language's or the machine's, and is to go. The reference
sources come nowhere near it; their largest unit, the kernel pool, keeps
27.6 MB.

**What the language allows.** Each subscript is an `INTEGER`, 32 bits, so
no one dimension has more than 2,147,483,647 elements. An array of several
dimensions may have more elements than that in all, and one of a single
dimension more bytes: 16 GB of `DOUBLE PRECISION`. Where an element lies is
then past what 32 bits count, and is worked out in 64 on a machine whose
addresses are that wide.

**What the reference compiler does**, tried with `DOUBLE PRECISION
A(20000,20000)`, 3.2 GB. It keeps a large local array in the program's
static data. On Windows the program does not link, with or without
`-mcmodel=medium`: an executable there holds under 2 GB of such data. On
64-bit Linux that option is what lifts the same limit; this was not
tried here. So its switch chooses how the machine code addresses static
data, which a translation has none of: a unit's block is taken from the
heap as the program runs. No setting is needed for the same reason, and
the same translation serves every system.

**What is to change.**

- **The size of a block and the places in it** are 64 bits wide: what the
  runtime is asked for, and what a unit adds to its block's address.
- **Where an element lies is worked out in 64 bits where 32 may not hold
  it**, and in 32 as today everywhere else. The translator knows the size
  of every array that is not an argument, so it chooses for each.
  - *A character array* needs it sooner than a numeric one: the place of
    an element is its number times its length in bytes, where a numeric
    element's number is multiplied by the machine as the address is
    formed.
  - *An array that is an argument* has no size the procedure can see,
    `A(LDA,*)`. Inside a project the translator sees every call and what
    is passed; for a procedure called from outside, a setting says that
    its subscripts are to be worked out in 64 bits.
- **A block the system cannot give is the runtime's
  `OutOfMemoryException`**, raised where the unit is first called. The
  translator checks no size against a machine it does not know.
- **Tests** that translate, compile and run an array past each of the
  bounds: 2 GB in bytes, and 2,147,483,647 elements. They need the memory
  and are to be marked so that a pipeline may leave them out.

**Not settled:** whether such an array should lie in the unit's block at
all where the program did not ask for it to be kept. The block is held
until the context is disposed, as the reference compiler holds static
data until the program ends; on the working side, under *Local buffers:
what is not built*, a place could be shared by procedures that are never
active together.

A later standard's arrays that are allocated as the program runs come to
the same arithmetic, with the sizes known only then.

[*A call that needs buffers of its own takes a frame*]: ../design/memory.md#a-call-that-needs-buffers-of-its-own-takes-a-frame
[*A common block is storage of the context, declared by each library and taken on its first use*]: ../design/memory.md#a-common-block-is-storage-of-the-context-declared-by-each-library-and-taken-on-its-first-use
[*A context's memory comes from one heap*]: ../design/memory.md#a-contexts-memory-comes-from-one-heap
[*A kept scalar is in a local while its method runs*]: ../design/emitted-code.md#a-kept-scalar-is-in-a-local-while-its-method-runs
[*Where a method keeps its local buffers is the context's to say*]: ../design/memory.md#where-a-method-keeps-its-local-buffers-is-the-contexts-to-say
[*An allocatable array of a routine is an address, a record of it, and its bounds as variables*]: ../design/language-90.md#an-allocatable-array-of-a-routine-is-an-address-a-record-of-it-and-its-bounds-as-variables
[*Small forms of later Fortran are taken where they are simple and change nothing*]: ../design/language-90.md#small-forms-of-later-fortran-are-taken-where-they-are-simple-and-change-nothing
