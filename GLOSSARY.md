# Glossary

What the words used in this repository's code and documents mean here, one
line each. A word of FORTRAN's own keeps the standard's meaning; it is listed
where the code leans on it. Why something is as it is belongs in
[`DESIGN.md`](DESIGN.md), and what is planned in [`PLANNED.md`](PLANNED.md).

## The program being translated

| Word | Meaning |
|---|---|
| Program unit | One main program, subroutine, function or block data subprogram: what FORTRAN compiles on its own, and what the translator writes one file for. |
| Entry point | A way into a subroutine or function: its own heading, or an `ENTRY` statement inside it. Each becomes a method. |
| Dummy argument | A name in a procedure's heading that stands for what the caller passes. |
| Actual argument | What a call passes for a dummy argument. |
| Stray argument | A dummy argument of one entry point named by the statements of another, which the language forbids and programs do in branches never taken. |
| Statement function | A one-line function defined inside a program unit and known only there. |
| Kept variable | A variable that holds its value between calls: one declared `SAVE` or initialized with `DATA`. It lies in its unit's saved state. |
| Procedure shape | What a unit's own calls show of a procedure it was passed: its result and the types of its arguments. |
| Reference sources | The FORTRAN 77 sources of the SPICE toolkit that are translated. They are never committed. |
| SPICE Toolkit | NASA's library for the geometry of space missions, named for what its kernels hold: spacecraft, planets, instruments, orientation and events. "NASA's SPICE Toolkit" in prose; the legal origin, Caltech under a contract with NASA, only where a licence is stated. |
| NAIF | NASA's Navigation and Ancillary Information Facility, the group at JPL that maintains and publishes the toolkit: the subject wherever its rules, its server or its support are meant. Never "the owner". |
| Main library | The library of the reference sources that everything else of them is built on; its routines are what a user of those sources calls. |
| Validation suite | The 192 programs by which the United States' standards institute tested a compiler of FORTRAN 77, kept with the tool that runs them against the reference compiler. |
| Second compiler | Another FORTRAN compiler, asked where the reference compiler's behaviour looks like an accident of its own: what two compilers do, a program may count on. |
| Hollerith constant | A count, an `H` and so many characters, `4HABCD`: text as FORTRAN had it before it had a character type, kept in numbers. |
| Reference compiler | The FORTRAN compiler whose behaviour the translation follows wherever the language leaves a choice. It settles questions by experiment. |

## The translation

| Word | Meaning |
|---|---|
| Translator | The library that reads FORTRAN and writes C#: source form, lexer, parser, analysis, emitter, passes and writer. |
| Emitter | The stage of the translator that decides how each program unit is done and makes its program tree. |
| Stack use | What a call of a procedure can take from the stack: its own method's `stackalloc` bytes and those of the deepest chain of calls beneath it, the just-in-time compiler's frames left out. |
| Block | One run of memory as the heap hands it out, and nothing else: what an arena takes its frames from, what a context carves the state of its program units from, what a file kept in memory grows by. It never moves. A common block is FORTRAN's own word for another thing. |
| Frame | The working buffers of one call of a procedure that may be running twice at once, taken as the call begins from the context's arena of frames, `DynamicLayoutArena`, and let go of as it returns. As against a place, which a procedure that runs once at a time has in the other arena for all its calls. |
| Local buffers | What one call of a unit's procedure needs only while it runs: the unit's local arrays and character variables that it does not keep, sets that share storage, and the places where values are made. A setting of the context's places them, `LocalBufferPlacement`. Local scalars are not among them, and are ordinary locals. As against saved state and context state. |
| Saved state | What one program unit keeps between calls, its kept variables, in a state block of its own for each library. No other unit sees it. As against local buffers and context state. |
| Implicit open | The connecting of a unit by the first statement that reads or writes it, where no `OPEN` did: as an `OPEN` would, to a file the context names from a template, `fort.{unit}`. Off unless the context is given the template. |
| Preconnected | Of a unit: connected before the program starts, with no `OPEN`, which is the language's word. The standard units are. As against a unit opened implicitly, at its first use. |
| Context state | What a context holds for all its libraries, which is what FORTRAN has the units of a program share: its units, the screen and keyboard, and the common blocks. As against saved state, which is one unit's. |
| Common block | Storage the units of a program share by the block's name, each laying it out with its own variables: FORTRAN's `COMMON`. Here a piece of context state, an object of the context that every library naming the block holds, with storage taken on its first use. |
| Shared memory | What a context holds that is shared by name: its common blocks, and in time what a coarray is. The context's `SharedMemory` says which block a name stands for to a library. As against saved state, which no other unit sees. |
| Arena | Memory a context holds for local buffers, each at a place laid out at translation, as against the stack. A setting of the context's says which of the two holds what. |
| Region | The part of a context's arena that the procedures of one translated project keep their local buffers in, each at its place. |
| Call scope | What a call that comes into translated code from outside it runs in: what is set up once for that call and let go of however it ends. A procedure that needs one and finds none of its own enters it. Not a scoping unit, which is where FORTRAN lets a name be seen. |
| Feature (of a call scope) | One of the things a call scope sets up, which a procedure says it needs: a copy of the arena, or data transfer on units followed. |
| Suspended (call scope) | Entered and not current: control has left translated code through a procedure passed as an argument and has not come back. A procedure entered meanwhile is given a call scope of its own. |
| Copy (of the arena) | One of the arena's layers, opened one on top of another. A procedure called through an argument runs in the next copy, so that it meets no buffer of the chain that led to it. |
| Program tree | A program unit once the emitter has decided how everything in it is done, with nothing of FORTRAN's left in it: a file of members, methods of statements, statements of expressions. It lies between the analysis and a writer. |
| Text block | The character constants of one translated library, each once, as bytes its class keeps in the assembly. A method reaches a constant by where it starts in the block. |
| Pass | A step that takes a program tree and gives one, an optimization or a lowering for a writer. |
| Writer | What walks a program tree and writes one language's source, choosing only spelling and layout. |
| Summary | What one program unit shows to the others: how it is called, and what it calls. Units are checked against each other by summaries, never by syntax trees. |
| Convention | The shape translated procedures present to their callers: how names are spelled, how a logical result comes back, where the length of a character argument goes. |
| Runtime | The small hand-written library translated code calls for what FORTRAN has built in: character values, input and output, integer powers. Its core is the static class `Fortran`, which is what generated code calls. |
| Kernel | The library the runtime stands on for work over many elements at once, `Dracocephalum.Numerics`, behind the runtime's core: routines that each do one thing over arrays, `MATMUL` first. Each dispatches: it chooses the arithmetic and the backend, and calls that backend's routine. Not a kernel of the SPICE Toolkit, which is a file of data. |
| Arithmetic | Which bits a routine of the kernel gives: strict, the textbook's, every operation rounded where the program writes it and every sum in the definition's order; or fused, Fortrania's choice of what is joined into one rounding and in what order, held to a level of nearness the program names, with one result for a level on every machine within one version; built for `MATMUL`. Which of the two a routine takes is its level's, `ArithmeticAccuracy`: strict at `Basic`, fused above it; the program's to choose, by `FORTRANIA_KernelArithmeticAccuracy`. A structure the routine takes as a type argument, `StrictArithmetic<T>` or `FusedArithmetic<T>`. |
| Backend | What works out a routine of the kernel: `Scalar`, one element at a time, which says what a result is; `Simd`, the platform's vectors, by default; a device beside the processor, far off. The platform's to choose, and never a change of bits. |
| Topology | What the machine has, found once: its vector instructions, cores and threads of each core, sizes of its caches; later its nodes of memory and devices. The word is hwloc's. Planned. |
| Planner | What chooses a plan for a routine of the kernel and its sizes from the topology: the micro-kernel, the sizes of the blocks, packing, threads, and later a device. The word is FFTW's. Planned. |
| Micro-kernel | The innermost routine of the kernel: a tile of the product held in registers, a few shapes made in advance, each calling nothing. The word is BLIS's. |
| Packing | Copying a block of a matrix into panels laid out as a micro-kernel reads them, so that it reads memory in order. |
| Descriptor | What an array that brings its shape with it is reached by, `FortranArrayDescriptor<T>`: the address of its data, the size of an element and the rank, and for each dimension a lower bound, an extent and a stride in bytes. The data is not in it. An array of FORTRAN 77 has none and is a bare address. |
| Allocatable array | An array of Fortran 90 declared with a colon for each dimension, which has its bounds and its memory from `ALLOCATE` until `DEALLOCATE`, or until the routine it is of is left. |
| Rank | How many dimensions an array has. A single value has none. |
| Extent | How many elements lie along one dimension of an array. |
| Temporary array | An array the translator makes for a statement over arrays that needs somewhere to keep values: a copy where two sides overlap, an array written out, what `TRANSFER` gives. Its memory is a frame taken where the statement is and given back after it. |
| Module | A program unit of Fortran 90 that is never called: a place with a name that holds constants, variables, types and procedures, which other units bring in by `USE`. It is a class nested in its library's: static for a module of constants, and one made with the library for a module that has procedures. |
| Internal procedure | A procedure of Fortran 90 that stands inside another unit, after `CONTAINS`, and that only that unit can call. One that uses nothing of the unit is written as a procedure beside it, under a name made of both. |
| Generic name | A name of Fortran 90 that stands for several procedures, given in an `INTERFACE` block. A reference means the one whose arguments it suits by number, type and dimensions; the translator settles which, and writes a call of that one. |
| Free form | Source as Fortran 90 writes it, with no meaning in the column a character stands in; fixed form is what FORTRAN 77 has. |
| Kind | A whole number that says how wide a number of Fortran 90 is, where FORTRAN 77 has a type for each width: here the bytes of one number, as the reference compiler has it. |
| Shape | Of an expression: how many dimensions it has and how many elements in each. A single value has none. |
| Translated layer | The emitted classes as they are, every argument a pointer. Fast, faithful and not meant to be pleasant. |
| Managed layer | The hand-written API over the translated layer, with .NET types, exceptions and safety. |
| Source | In a translation's settings, one FORTRAN library: its files and the name of the class they become. |
| Project | In a translation's settings, one assembly, made of one or more sources. At run time, the object every library of it gives as its `Project`, by which a context tells projects apart. |
| Forwarder | A static method that finds a library in a context and calls one of its routines; its address is what stands for the routine where a procedure is passed as an argument. |
| Variance | A place where translated code or the runtime knowingly behaves otherwise than the reference; each is listed in [`VARIANCES.md`](VARIANCES.md). |

## The program as it runs

| Word | Meaning |
|---|---|
| Context | One running FORTRAN program: its units and files, its screen and keyboard, the memory its libraries keep variables in, and one instance of each of its libraries, made when first asked for. It serves one caller at a time. Two contexts share nothing but what their host gives both, a `FortranIO` and its files say. |
| Heap | Where a context's memory comes from, a block at a time: native memory unless a host gives another. A context's own part of it is its `FortranHeapContext`. |
| Handle | A number that stands for a context where an object cannot be passed, in code that is not .NET above all. |
| Library | A translated class, and an instance of it: one FORTRAN library as one context has it. It computes, and is handed everything else by its context. |
| State block | The run of bytes in a context's memory where one program unit's kept variables lie. |
| Element | One value of an array, what one set of subscripts names: a number, or one piece of text of the array's length. The language's own word. |
| Element unit | What an array's address points at, the `TElementUnit` of `FortranArrayDescriptor<TElementUnit>`: a number for an array of numbers, whose element is one, and a byte for text, whose element is as many as its length. Not a unit, which is a file's number. |
| Element size | The bytes of one element: its element units times the size of one. The descriptor's `ElementSize`, the `elem_len` of the descriptor Fortran gives C. |
| Stride | The bytes from one element to the next along a dimension of an array: the element size where the elements lie together, more in a section that passes some over. The `sm` of the descriptor Fortran gives C. |
| Unit | A number by which a FORTRAN program refers to an open file. Units belong to the context, so every library of a program sees the same file under the same number. Not a program unit, which is the other thing FORTRAN calls a unit and is written in full where the two could be taken for each other. |
| Data transfer | What a `READ`, a `WRITE` or a `PRINT` does, the standard's word for them: a data transfer statement. On a unit, as against one on a character variable. |
| Active transfer | The data transfer in progress on a unit, which the unit notes while its statement runs: a second statement on that unit is refused meanwhile, as the language has it. The note is over when its statement ends, or when the call scope the statement began in is left. |
| Standard units | Units 6, 0 and 5: the screen, the error output and the keyboard, until a file is opened on them. |
| Record | What one input or output statement transfers: a line of text, or a run of bytes of fixed length. |
| Direct access | Reading and writing records by their number, in any order. |
| Sequential access | Reading and writing records one after another. |
| Formatted | Transfer as text, by a format or list-directed. Unformatted transfer copies a value's bytes as they are. |
| Format | A character value that says how the items of a statement are laid out in records. |
| List-directed | Formatted transfer with no format, where each item's type says how it is written or read. |
| File provider | A source of bytes for a name: a disk, memory, streams a host mounts, the console. It says whether a file is there, opens it and deletes it, and decides nothing of how the file is treated. |
| `FortranIO` | What a host sets up once for input and output and may give to several contexts: the providers by name, and the rules. A context's own part, its units and the statement that is open, is its `FortranIOContext`. |
| Rule | Of a `FortranIO`: a condition on a file's name or on who asks, the provider the file is from, and how it is treated: held in memory as a snapshot or mapped, kept from changes, kept after it is closed. |
| Test family | One routine of the reference sources' test program, named `F_` and what it tests, holding the test cases of one routine or a few. The program runs 400 of them. |
| Status | The number an input or output statement gives: zero for success, negative at the end of a file, positive for a failure. `IOSTAT` receives it. |

## What is not ours, and what the documents call it

A thing has a word of its own here where it has a part in how the
translator is made, a role: the reference compiler, the second compiler,
the reference sources. A sentence that says what one product was seen to
do names the product, with its version where the sentence is of a run.
What has no row below is called by what it is, a role or a kind, until
the owner has said that its name may be used; and a thing whose name may
not be used has no row here, and no file of this repository says which
it is.

| Called | What it is here | How what is said of it is known | Measurements of it |
|---|---|---|---|
| gfortran | the reference compiler | run as a program; what it was seen to do | published, the processor and the system with them |
| Intel's compiler, ifx | the second compiler | run as a program, and nothing of it read or taken apart | in the plan for optimization; whether its terms allow them to be published is in [`TODO.md`](TODO.md) |
| nvfortran | a compiler looked at for its options | its published documents | none |
| flang, of LLVM | a compiler looked at for how its runtime is made | its published sources and documents | none |
| The SPICE Toolkit, of NAIF | the reference sources | its published sources, which are never committed | of their translation: [`README.md`](README.md) |
| FCVS 2.1, of NIST | the validation suite | a saved copy in a repository of its own | of its translation: [`README.md`](README.md) |
| Mono, CoreCLR | the runtimes of .NET a translation runs on | run, each on the machines named with what was seen | published |
| `Dracocephalum.Numerics` | the kernel the runtime stands on, of the same owner | its package and its repository | its repository's |

- **What is said of another's product is what it was seen to do**, or
  what its maker published, and never what its maker thinks or means.
- **Nothing here says that anyone named looked at this work** or
  approved it.
