# The code that is written

The shape of the code a translation writes, and the choices made for its
speed, each with what was measured. One of the parts of the design, which
[`DESIGN.md`](../../DESIGN.md) lists.

The emitter writes each program unit as methods of one partial class, every
argument a pointer. These are the choices it made.

## A library is one class, and a program unit one file of it

The code translated from one set of sources is a single partial class, and
each program unit adds its methods to it in a file of its own. An instance
of the class is one independent copy of the library: every routine is an
instance method, and everything the FORTRAN keeps between calls belongs to
the instance. Being partial, the class also takes hand-written files, which
is how a routine the translator is told to leave out is supplied.

A library that calls another, as the reference sources' support library
calls their main one, is a class of its own. Both are made over the one
context of their program, and the second finds the first there. They may
be one project or two: two are translated apart, the first's summary kept
beside its project file and the translation of the second reading it, as
`translation.md`, [*A project is translated apart by the summaries of
those it calls into*][], has it; [*What is translated is set out in
settings files, and the project is its own*][], there too, says how each
is described.

A main program is a method like any other, and where a project is
scaffolded as a program a `Main` is written that makes the context, gives
it the console and the command line, lets it run commands, calls that
method and returns the exit code. A library has none.

`STOP` throws an exception of the runtime's, from any depth, and so does the
`EXIT` the runtime supplies. The statements are `throw Stop(_context, ...)`
and `throw Exit(_context, ...)`: the runtime gives the exception, having
written what the context's units hold of their files, and the statement
throws it, so that whoever reads the code sees the program end there and
what follows is known not to be reached. A procedure of the program's own
named `EXIT` is called as any other. The `Main` catches the exception and
returns its code; a program that hosts the library catches it like any other, and is not
ended by a routine it called. The reference sources do end the program from
library code: their default action on an error calls `EXIT`, and two files
of the main library have a `STOP`.

## Every argument is an address

A number or an array of numbers is a `double*`, `float*` or `int*`, a
logical value an `int*`, and text a `byte*` with its length in bytes beside
it, which is how FORTRAN itself passes a `CHARACTER` argument. Translated
code calls translated code the same way. Addresses and not spans, because
that is what the source language does:

- A FORTRAN call passes an address and nothing else. A routine may be
  handed `A(3)` and treat it as the start of an array, and many arrays
  are declared with no size at all. A span needs a length that the source
  does not have.
- An array access stays an array access: `STATE(I)` becomes
  `state[i - 1]`, so translated code can be read beside the routine it
  came from.
- The same array is often passed as both input and output, which an
  address permits without ceremony.
- An interface for callers outside .NET needs this shape anyway, and
  becomes a forward of one line for each routine.
- There is no bounds check, and one register for each argument.
- Programs pass arguments that do not agree with what the procedure
  declares, and an address honours each as the original does: a single
  variable or a constant where an array is expected, a whole array where
  one value is, a double precision array to a routine that moves
  integers, a logical or double precision variable where an integer is
  expected. Where the types differ the emitter casts the pointer. A
  function called as a subroutine has its value dropped.

## A store the language forbids does what it does in a compiled program

Memory is reached by addresses that nothing checks, for speed, so a
program that breaks the language's rules fails as it would built by any
compiler of FORTRAN. This is a choice of the convention and not a reading
of the language: the checked ways of reaching memory are planned under
*The language written and the safety of what is written are two choices*
in [`docs/planned/product.md`](../planned/product.md).

- **A store outside an array, past the end of text, or through a
  constant** lands where the address points. Where the memory is
  protected the system stops the process with an access violation, at
  the faulty statement; where it is not, the store changes whatever lies
  there.
- **The process that ends is the host's.** .NET does not let an access
  violation be caught, so a translation called from a larger application
  takes that application down with it, as a native library of FORTRAN
  called from .NET does.
- **Which memory is protected is the system's and the host's to say, and
  not the translation's.** A constant is read-only under one runtime
  and one way of loading an assembly, and not under others, where a
  store to it succeeds and is seen by every later use of it: [*A
  character constant's address is taken as it stands*][] has which. A
  native program is the same: its loader makes constants read-only, and
  a system without protection lets the store through.

None of these is listed as a variance: each is a program the language
does not allow, and each fails here as it does elsewhere.

## Nothing an address reaches may move

What outlives a call, the variables a unit keeps, is native memory that the
context owns and frees when it is disposed. A method's other arrays and
character variables are on the stack or in the context's arena, as the
context says. A managed array is never handed inward without being pinned
for the length of the call, which is for whoever calls a translation from
managed code to see to.

## A character constant's address is taken as it stands

The compiler stores the bytes of a `u8` literal in the assembly itself, and
the span it yields points into the loaded image: memory that was never on
the managed heap, so nothing can move it, and no `fixed` block is needed. A
constant passed as an argument therefore costs nothing but its address.
Measured on .NET 10.0.11, x64: the address was unchanged after five
compacting collections, the page belonged to the assembly's image and was
read-only, and the byte after the constant was zero. Three limits come with
it:

- It holds for as long as the assembly is loaded. Loaded into a
  collectible context and unloaded, the image and every such address go
  with it; a translation is not to be used that way.
- It is not extended to an ordinary `string` literal, which lives on the
  heap and stays put only by a detail of the implementation.
- It is extended to constant data wider than a byte only through a span
  of constants the compiler gives, `ReadOnlySpan<double> X => [...]`,
  never by reading the image's bytes as a wider type. The image stores
  such data little-endian, and `RuntimeHelpers.CreateSpan`, which the
  compiler calls for such a span, leaves the order to the runtime: a
  named constant that is an array of numbers is given so, [*A named
  constant that is an array lies where the translation keeps its
  constants*](language-90.md#a-named-constant-that-is-an-array-lies-where-the-translation-keeps-its-constants).
  A number given as an argument is stored in a local of the method and
  that local's address passed, and the values of `DATA` statements are
  stored into a unit's block on its first call, which a variable given a
  value by `DATA` needs in any case, being both writable and the
  context's own.

Being read-only is useful in itself: translated code that writes through
the address of a constant, which FORTRAN forbids and faulty code does,
stops at once and does not go on with a changed constant, as long as the
assembly was loaded from a file by CoreCLR, .NET's runtime on x64 and Arm.
It is so nowhere else:

- **An assembly loaded from a stream**, as the tests here load what they
  compile, is a copy in ordinary memory, and a constant there is not
  protected.
- **Mono reads an assembly into ordinary memory even from a file**, on
  any machine. Mono is the runtime .NET has where its own has not been
  brought, s390x Linux among them, and one a host may choose elsewhere.
  Measured by reading the process's map of its memory, Mono's page of
  the constant was its heap, and writable, on x64 Linux under .NET
  8.0.34 and on an emulated s390x Linux under .NET 10.0.16, where
  CoreCLR's was the file's own and read-only.

What a store to a constant does there is under [*A store the language
forbids does what it does in a compiled
program*](#a-store-the-language-forbids-does-what-it-does-in-a-compiled-program).

## A value with no address is passed through an expression

A constant or an expression given as an argument has to be stored somewhere
its address can be taken. A statement before the call would do that, but a
call can stand in the condition of an `ELSE IF` or a `DO WHILE`, where there
is no place for a statement that runs each time the condition does. So the
store is itself an expression: `Arg(&__i1, n + 1)` stores into a local set
aside for it and returns its address, and the just-in-time compiler inlines
it to the store. The locals are reused from statement to statement.

## FORTRAN names are written in lower case, and the methods keep their spelling

A variable `STATE` becomes `state` and the subroutine `VADD` stays `VADD`,
so no variable can meet a member of the class, the two differing in case,
and the code reads beside its source. A name that is a C# keyword once in
lower case takes the `@` escape. What the emitter adds begins with an
underscore, which begins no FORTRAN name: a field or a method with one, a
local with two.

## A name the emitter derives is obvious before it is idiomatic

Code written by hand is named by someone who can see what is around it; the
emitter names things for every source it will ever be given, and its reader
is usually setting the output beside the FORTRAN. So a derived name, a
method beside a procedure's own (`_VADD_core`, `_VADD_with_arena`), a field
the emitter adds (`_region`, `_io`) or a local (`__locals`, `__s1`),
has four properties, where C#'s own style would give `VADDCore`:

- **The source name is kept whole**, so the output maps back to the source
  by eye and by search. `VADDCore` would run into the name, and since
  FORTRAN names ignore case and the usual extensions allow them longer than
  six letters, it could be read as a routine `VADDCORE`.
- **No source name can take its form.** It begins with an underscore, which
  begins no FORTRAN name with any extension, so no source can make a name
  that meets it; the emitter cannot check every source in advance.
  - **One underscore is a field or a method, two a local**: `_textBlock`
    is the class's and `__text` the method's copy of it, `_state_VADD` and
    `__state`. A name that begins with one underscore is then a field
    wherever it is read, as C#'s readers expect. The language keeps names
    with two underscores together for the compiler's own use, and the
    compiler takes them all the same but for four words of its own, none
    of which the emitter makes.
  - **Both compilers refuse a name that begins with an underscore**, the
    reference compiler with its loosest settings and the second compiler
    alike; and Fortran 90 could not allow one, since `0.5_WP` would then
    read two ways.
  - **A local named after one of the program's has a number after it where
    the unit has that name already.** The length of the text `NAME` is
    `name_len`, an argument or a kept variable held in a local `n_value`,
    what a passed procedure belongs to `f_target`, the bytes of an array
    sized at the call `w_bytes`: each keeps the source name in front, and
    so is a name a program may have. Beside a `NAME_LEN` of the unit's,
    the length is `name_len2`.
- **A search finds a procedure's names together.** `_VADD_` finds every
  method derived from `VADD` and nothing else, where `VADD` alone also finds
  `VADDG`.
- **The role is one affix, the same everywhere, and the platform's word for
  it where there is one.** `_core` is the method that does the work behind a
  public one that checks first, the `XCore` of .NET's own patterns, as
  `DisposeAsyncCore`; `_with_arena` says what the variant adds.

The C# style analyzers do not read these files, which open with
`// <auto-generated>`; these rules are the emitter's own and are kept here.

## The emitter is tested by running what it writes

The tests translate FORTRAN, compile the result with the C# compiler as a
library, and call it. The values they expect are the ones the reference
compiler's program prints for the same source, so the tests say what the
code does and not how it reads. One test compares text, to keep the shape
above from drifting unnoticed.

## An expression is a tree before it is text

The emitter does not write an expression: it builds one, of nodes that say
what is computed and from where, a local, what lies at an address, an
element so far on from one, an operator, a call, a conversion, and a writer
turns the finished tree into C#. The writer chooses spelling and parentheses
and nothing else, from how strongly each node binds, so the emitter never
asks where parentheses go and never reads its own text back to find out what
it wrote. Two things are told apart in the tree that look alike in the text.
The program's own arithmetic keeps the grouping the source gave it, since
the order in which real numbers are added changes the last digit; the
translator's own, an address or a length or a position, is whole numbers
that it made up, where grouping does not matter, and has nodes of its own
that a pass may fold. And parentheses the source wrote are a node, because
they fix how an expression is evaluated; every other pair is the writer's.

## A program unit is a tree before it is a file

What holds for an expression holds for all of it. A statement is a node: an
assignment, a call, a branch, a loop, a return, a line of comment. What
stands at the top of a method is nodes, a taking from the stack among them,
which says what is taken and how much and not how C# spells it. A method is
its name, its parameters, the comments about it and its statements; a file
is the unit's name, the class it is a part of and its members, the unit's
block of kept variables and its loader first. The emitter builds that tree
and decides everything; one writer for expressions, one for statements and
one for a file turn it into C#, and choose spelling and layout. Nothing
reads emitted text back any more, and what was collected as text and
searched to decide a blank line is asked of the tree. It was moved a part at
a time, each part checked by translating the reference sources and comparing
every file with the one before. Five passes change it before it is
written, in this order: the layout of local buffers, equality of character
values, the loops over an array done at once, the scalars kept in locals,
and the character constants' block. The sections below have each but the
first, which is `memory.md`'s.

## Constants are joined when translating

The values of literals and named constants are known then, so a
concatenation of them alone is written as one literal, however it is
grouped, and needs no place at all; constants side by side among other
values are one piece. Most of the reference sources' concatenations are of
this kind, an error message or a test's title written across continuation
lines: of 18,062 joined when run, 442 are left. The bytes are the same, so
there is no setting for it. That is the rule for what the translator writes
more simply than the source says: what keeps the behaviour exactly is always
done, and only a different behaviour would be a choice, among the variances.

## A constant worked out of an expression has the expression beside it

A named constant is declared with its value, which the translator works
out of the expression a `PARAMETER` statement gives it. The number alone
does not say what it is of, so the expression is written beside it as a
note, as a program might have written it:

    const double s = 0.479425538604203 /* SIN(HALF) */;
    const int m = 9 /* 2 * N + 1 */;

A constant a module shows is written the same way in the module's class.
One written outright, a literal with a sign or without, has no note: the
value says all there is. The note is for whoever reads the
code and is not the source: its spacing is its own, and a number written
with a kind is the number of the type the kind names, `0.D0` for
`0._DP`. Whatever is worked
out as a program is translated is to be written so, with what it was
worked out of beside it.

## Equality of character values is tested as equality

The emitter writes every comparison of character values as the runtime's
`Compare`, which orders two values of any lengths, and a question about how
it came out. Where the question is whether they are equal, a pass writes
less: one byte against one byte is a comparison of the two bytes, `*c ==
'U'` or `*(name + i - 1) == *c`, and anything else is the runtime's
`IsEqual`. The reference sources' main library has some 1,600 such tests
against a constant, most of them in chains where all but one fail, and some
200 between two variables, one of which every traced routine makes as it
returns. A comparison that asks for an order stays `Compare`.

- **`IsEqual` compares the first bytes where it is used and calls for
  the rest.** A test that fails on its first byte, as most in a chain do,
  takes a sixth of the time `Compare` took; one that holds takes between
  the same and a little over half. It takes its two values either way
  round.
- **The rest compares up to 64 bytes itself**, in the overlapping pieces
  `Assign` copies in, below: the bytes the two values share, and then
  the blanks the longer must end in. Only more than 64 of either go to
  the framework's comparison and search. Against the framework for every
  length, and once the first bytes agree, a routine's name of six
  characters against a place of thirty-two takes six tenths of the time
  where they are equal and four fifths where they are not; thirty-two
  against thirty-two takes seven tenths, and five against eight four
  fifths.
- **The whole test written in line was measured too, and not taken**,
  `ConstantEqualityTrials`, which sets the three ways side by side. It
  is faster where the values are equal, but it is several calls for the
  just-in-time compiler to write in line, and in four methods of the
  reference sources it used up what that compiler allows a method, after
  which the method's other small calls were no longer written in line
  either. One comparison of two bytes uses next to nothing of it.

## A short character value is assigned without the framework

An assignment of character values is the runtime's `Assign`, which copies as
much as fits and fills what room is left with blanks. Most of what a FORTRAN
program assigns is a name of a few characters into a variable of a few
dozen, and the framework's copy and fill, made for any number of bytes, take
longer to begin than that takes to move.

- **One character assigned to one is a store.** `OUT(I:I) = IN(J:J)` is
  written `*(@out + i - 1) = *(@in + j - 1)`, and a constant as its
  byte; one position written twice, `TEXT(I:I)`, is known to be one
  character whatever `I` is. A store takes a sixth of the time the call
  took. The reference sources' main library has some 400, most of them
  in loops that move text a character at a time.
- **`Assign` copies and fills up to 64 bytes itself**, as two or four
  pieces that cover them and overlap where the count is no multiple of a
  piece: sixteen bytes, eight, four, or single ones. Every piece is read
  before any is stored, so the two values may overlap as before. More
  than 64 bytes go to the framework. Against the framework's copy and
  fill for every length, six characters into thirty-two take a little
  over half the time, twenty-eight into eighty three quarters, and a
  blank into eighty nine tenths; a copy with nothing to fill, and one of
  a single byte, take the same.
- **A length the compiler can see was fast already.** Where both lengths
  are written in the call and the just-in-time compiler writes `Assign`
  in line, it writes the copy out for that length, with either form. The
  figures above are for the other kind: a length worked out as the
  program runs, or a call not written in line.

## A scalar argument is kept in a local

Every argument is an address, and a method that reads and stores a number
behind one does so in memory each time: the compiler cannot know that no
other address of the method reaches the same place, so it keeps nothing of
it in a register across a store. FORTRAN 77 does know: no two arguments of a
procedure may be the same storage where either is given a value (ANSI
X3.9-1978, 15.9.3.6), which is what lets its own compilers do the same. So
an argument that is one number or logical value is read into a local where
the method starts, used there, and stored back where the method ends, under
a remark that says so:

    /* Scalar arguments, kept in locals while the method runs: ... */
    double x_value = *x;
    double c3_value = *c3;
    ...
    c3_value = 1.0 - x_value * pairs[i - 1] * c3_value;
    ...
    *c3 = c3_value;

- **A statement that passes the address on is bracketed.** Before a call
  or a transfer that is given the argument itself, the local is stored
  where the method has given it a value; after it, the local is read
  again, since what was called may have stored to it.
- **Some arguments are left behind their addresses**, where the above
  cannot be done simply or gains nothing: one whose address is passed on
  in the condition of a branch or a loop; one a single statement both
  reads and passes on, since what is called may store before the value
  is read; one a statement function names; one never read; and one read
  no more often than it would be read again around the statements that
  pass it on, unless a loop reads it. Arrays and character values are
  always behind their addresses.
- **A call that breaks the rule is looked for, and the procedure it calls
  written without the locals.** The translator sees every call of a
  project: where two arguments are one variable, an array and an element
  of it, one element written twice with the same subscripts, or names an
  `EQUIVALENCE` lays over each other, and the procedure called gives
  either a value and could keep either in a local, those two arguments of
  it stay behind their addresses, and the call is listed in the run's
  result, `AliasedPlaces`. Two elements of one array written differently
  are taken for two, as the language asks and its compilers assume.
  Character arguments are no concern: text changed in place, which
  libraries allow, is never in a local.
- **A call through an argument reaches any procedure.** Where one passes
  one storage twice, every procedure of the project that is passed as an
  argument keeps all of its arguments behind their addresses.
- **A project is translated the same whichever others are translated with
  it.** A call from another project that breaks the rule changes nothing
  in the project called, which may be compiled already, and is warned
  of. A caller outside every translation, a host's own code, is not seen
  at all, and has to keep the rule as a FORTRAN caller would.
- **A setting leaves every argument behind its address**,
  `"argumentAliasing": "allowed"` under `emit`, for sources that break
  the rule where the translator cannot see it.
- **A method that ends by an exception stores nothing back.** That is a
  procedure it called stopping the program, after which FORTRAN has no
  values either.
- **A local is read again after every statement that passes its address
  on, whatever is called.** Leaving the reading out where the procedure
  called only reads the argument was measured and gains nothing: a
  bisection with one such reading taken out of each turn takes the same
  time. A value kept across a call is read from memory after it in any
  case, from the stack where not from behind its address.

Measured in `tools/trials`, `ScalarArgumentTrials`, on the series
of the reference sources' `STMP03`, two loops of nine turns over one
argument read and one stored: 0.65 of the time through the addresses,
half of the pairs between 0.62 and 0.67, the same bits. On the reference
sources' own tests the gain is small: fifteen of the families that
compute most, run one after another five times each way, took 0.965 of
the time, a family's own times varying by more than that from run to run;
over all the quick families run together, nothing that can be told from
the noise. The translation of the main library keeps 1,391 arguments in
locals, in 607 of its 1,420 files, and its tests pass with the same results,
the 8,604 values compared with the reference compiler's among them.

## A kept scalar is in a local while its method runs

A single number or logical value that a unit keeps between calls lies in the
unit's block, and a method reaches it by an address as it reaches an
argument, with the same cost: read and stored in memory at every use, a
loop's counter among them where the unit keeps everything, as many of the
reference sources' do. No other name reaches such a variable, unless an
`EQUIVALENCE` lays one over it, so the same pass reads it into a local where
the method starts and stores it back where the method ends, under a remark
of its own:

    /* Kept scalars, in locals while the method runs: ... */
    double sum_value = *sum;
    int i_value = *i;
    ...
    for (i_value = 1; i_value <= __last1; i_value += 1)

- **A call that may come back into the unit is bracketed.** FORTRAN 77
  forbids a procedure to call itself by any way round, another of its
  entry points included, and programs do it all the same where an error
  is reported from inside what reports errors. What comes back reads and
  stores the same variables by addresses of its own. So before such a
  call every kept scalar the method has stored is stored, and after it
  every one is read again.
- **Which calls may come back is worked out from the project's calls.**
  A call may if what it reaches, followed through the project, includes
  the calling unit; if anything it reaches calls through a procedure
  argument, which may be any procedure, one of this project passed by
  another among them; if it goes to another project and passes a
  procedure; or if it goes to a procedure the translation does not have.
  A procedure of another project that is passed none cannot come back:
  it does not know of this one. A project is translated the same
  whichever others are translated with it.
- **A call that is passed the scalar itself** is bracketed for that one,
  as for an argument, whatever it reaches.
- **Left behind its address** is one under an `EQUIVALENCE`; and, as with
  arguments, one whose address is passed on in the condition of a branch
  or a loop, one a single statement both reads and passes on, one a
  statement function names, one never read, and one read too seldom to
  pay. A condition that calls what may come back counts as passing every
  kept scalar on, and so does a statement function that calls a
  procedure.
- **There is no setting.** What the pass relies on is seen when
  translating, and where it is not seen the scalar is left.

Measured in `tools/trials`, `SavedScalarTrials`: a bisection
whose every variable is kept and which calls a series on each turn, the
shape of the reference sources' `PROP2B`, takes 0.92 of the time, and a
loop whose counter is kept and which shifts twelve elements 0.36, the
same results from both. In the translation of the reference sources'
main library and its support library the pass applies in 475 methods of
289 files, and of 236 loops whose counter lay in a unit's block 36 are
left. On their tests: fifteen of the families that compute most, run one
after another four times each way, took 0.977 of the time, two of the
four pairs showing nothing; all the quick families, run one after another
twice each way, show nothing. The 8,604 values compared with the
reference compiler's are the same.

## A block of kept variables holds no memory until it is written to

A unit's kept variables lie in a block of its own, handed out zeroed on
the unit's first call and tested for where a method starts: `memory.md`,
[*What a unit keeps between calls lies in a block of the instance, and is
a pointer inside the method*][]. What that costs was measured on Windows,
for the reference sources. The six largest blocks of their main library,
89 MB together, zeroed as the runtime asks for them, took 3.6 ms to get
and added nothing to the memory the process holds until written to, only
to what it has reserved; written to on every page and then freed, 17 ms
to free. The test on entry is a load and a branch, and shows in no
profile. Linux and macOS are not measured:
[*Measurements still to make*][].

## A loop that copies or fills an array is done at once where it is long

A `DO` loop from the first element, one at a time, whose one statement
stores to the element of its turn from the same element of another array or
from a value it does not change, keeps its loop and gains a second way
beside it, under a remark that says so:

    /* A long run is done at once and a short one by the loop; ... */
    if (ShouldMoveElements(vin, vout, __last1))
    {
        i = MoveElements(vin, vout, __last1);
    }
    else
    {
        for (i = 1; i <= __last1; i += 1)
        {
            vout[i - 1] = vin[i - 1];
        }
    }

- **A length known when translating is decided then.** A loop to a
  number, or to a constant the procedure names, is left as it was
  where that is under sixteen; a longer fill is the runtime's alone,
  with no loop beside it; a longer copy keeps both, since whether two
  arrays overlap is not known until the program runs.
- **A setting writes the loop alone**, `"arrayLoopOptimization": "disabled"` under
  `emit`, and the remark above each such loop names it.
- **Otherwise the program chooses as it runs**, `ArrayLoopTrials`. The runtime's copy is
  taken for sixteen elements or more, where it is from a sixth faster
  than the loop to six times as fast over a thousand, and not where the target starts inside the source
  after its start: there the loop reads what it has just written, which
  a copy made at once does not. A fill is taken by its length alone.
- **The runtime's forms are calls that give back the loop's variable.**
  Written in line they made every run of three elements a third slower,
  since the procedure then kept its length across a call of the
  framework's; as calls that return it, a short run costs between what
  it did and a sixth more.
- **Few loops, in procedures that much else calls.** The reference
  sources' main library has nineteen such loops, among them the ones
  that copy and clear arrays for the rest. Over their test suite those
  are called 640 million times: 385 million of the calls are for fewer
  than eight elements, and four fifths of the elements moved are in
  runs of eight or more.
- **A loop that looks for a whole number is looked through by the
  runtime.** A loop from the first element whose one statement tests the
  element of its turn against a whole number and, where they are equal,
  does what ends in a return, is written as the runtime's `FindElement`
  and one test of where it stopped, with the loop beside it for a run
  under sixteen as for a copy. The first find is then the only one, and
  nothing the loop does changes what it compares. The framework's search
  looks at several elements at a time: forty elements and two hundred
  take a third of the loop's time where the value is the last, and four
  the same, `SearchLoopTrials`. A loop over real values is left: its test tells a value that
  is no number from itself, and the framework's search does not. The
  reference sources have one such loop, `ISRCHI`, which the rest call
  to look a number up, and which took 1.6% and 3.3% of two profiles of
  their tests.
- **The small routines for vectors and matrices are left to the
  translator.** `VDOT`, `MXV`, `MXM`, `VCRSS` and their like could each
  be a unit left out and written by hand with the framework's vectors.
  Looked for in the same two profiles and not found: none of the four
  takes a fiftieth of a percent as a method of its own, and of their like
  only two show, at about one percent of one profile each. A routine this
  small is written in line where it is called and its time counted there,
  so this says that none is a place where time goes, and not that they
  take none.

## A library keeps its character constants in one block

A constant written where it is used, as a literal of bytes whose address is
taken, is several calls for the just-in-time compiler to write in line, and
that compiler writes only so many in line in one method. A method with some
hundreds of constants uses the allowance up; from there on each constant is
a call with a slot of its own in the method's frame, and every other small
procedure of the runtime the method uses is a call too. Measured on the
reference sources' test program, a method of 1,500 lines took 68 KB of frame
that way. So a pass gives each constant a place in a block that the
library's class keeps, in a file of its own, and a method takes the block's
address once and adds a number to it, with the constant written beside the
number as a note: `__text + 310 /* "thu w" */`. The same method then takes
456 bytes.

- **One block for a library, each constant once.** Units share a
  constant they both have. The price is that a constant added to one
  unit moves those after it, and the files of the units that use them
  are written again.
- **Each constant ends in a zero byte and the next starts on a multiple
  of eight.** Nothing needs the zero, a length being passed with every
  address; it keeps a read past the end from giving the next constant.
- **The bytes are in the assembly**, as a literal's are, so nothing is
  made when a program starts, and a procedure that stores into a
  constant it was passed fails as it did.
- **A named constant that is an array of text is one constant of the
  block**, reached by a name and not a number: `language-90.md`, [*A
  named constant that is an array lies where the translation keeps its
  constants*][].
- **A setting writes them the old way**, `"textConstantPooling":
  "disabled"` under `emit`: each constant where it is used, as the FORTRAN has it, for a small program
  or for whoever reads the translation.

## A format written in the source is read once for its library

A statement that gives the runtime its format as text has the runtime
look for it at every statement among the few formats it keeps as read,
and read it again where it has let go of it: `input-output.md`, [*A
format is followed as the items come*][]. A format that is a constant
of the source, which most are, needs neither. So a pass gives each a
field of the library's class, in a file of its own, and a statement
gives the text with the field, which the runtime fills with the format
read the first time a statement reaches it:

    var __writer1 = _io.BeginFormattedWrite(ProgramUnits.SHOW.Value, 11, SpecOf("(1X,I3)"u8, ref _format1));

- **It is every format whose text the translator has**: one of a
  `FORMAT` statement named by its label, one written in the statement,
  and a named constant, in a `READ`, a `WRITE` or a `PRINT`, on a unit
  or on a character variable. No count and no size decides.
- **A format put together as the program runs stays text**, a
  character variable or expression, and so does one chosen by a label
  an `ASSIGN` gave a variable: neither has one text to read ahead. The
  runtime finds it among those it keeps, as before.
- **The text stays in the statement**, beside the field, so that the
  statement says its format as the FORTRAN does and the field needs
  no note to say what it is of. `Fortran.SpecOf` gives the field's
  format where it holds one, which is a test of the field written
  into the statement as it is compiled, and reads the text where it
  holds none, in a method apart that is called once.
- **One field for a library, each format once.** Units share a format
  they both have, by its text as it is written: two that say the same
  and differ by a blank are two.
- **The field is the class's and not a context's**, since what is read
  depends on the format's text alone and nothing changes it: no
  setting, no unit, no statement. Every context and every thread uses
  the same one, and it is read once for as long as the program runs,
  however many contexts a host makes.
- **It is filled where it is first reached, with no lock and no
  `volatile`.** Two threads that find it empty at the same moment each
  read the format and each store what they read; the two are alike,
  one stays, and each statement goes on with its own. The platform
  gives a reference stored in a field whole, and whoever reads it the
  object as it was made: its memory model, under *Object assignment*
  and *Atomic memory accesses*.
- **Filled when the class is first used, every format at once, was not
  taken.** The platform would then know the field never changes and
  leave out the test for an empty one; but a library with many formats
  would read them all, reached or not, in one method run before
  anything else of the class.
- **Measured, `FormatLookupTrials`**, a line of three short texts, in
  three rounds of 300 pairs on a hosted machine, an AMD EPYC 9V74,
  each against the format found first among the eight kept, which is
  the best the runtime does with text:

  | The format | Ratio over the rounds |
  |---|---|
  | given read already | 0.95 to 0.97 |
  | found last of the eight | 1.13 to 1.14 |
  | read at every statement, as where more than eight are used in turn | 2.74 to 2.82 |

  The line is a short one, so before a line of numbers the share is
  less. On the statement and not on a program: the reference sources'
  libraries have 116 formatted statements, 110 of them with a format
  of the source, 19 formats in all, and their tests are not expected
  to show it.
- **A setting has each statement give its text**,
  `"formatPooling": "disabled"` under `emit`, for whoever reads the
  translation.

### Trade-offs taken

- **A statement is longer to read**, the field and the call that fills
  it where the format alone stood. The format is still written at the
  statement, so nothing has to be looked up to read one.
- **The formats read stay for as long as the program runs**, where a
  context let go of its own as it was disposed. They are small, and as
  many as the source has.
- **A statement given a format takes a format read or its text**, two
  methods of one name, so a span made from an address and a length is
  written with its type where it is a format: `new ReadOnlySpan<byte>(f,
  7)`.

## The sine and the cosine of one angle are worked out at once

A program that turns something takes the sine and the cosine of one
angle, `S = SIN(A)` and `C = COS(A)`, and the two share most of their
work: the angle brought into range and the table read. The runtime has
a function that gives both, `SinCos`, and a pass writes one call of it
where the emitter wrote the two: `var sinCos = SinCos(a);` before the
first, and `sinCos.Sin` and `sinCos.Cos` where the functions stood.

- **The results are the two functions', bit for bit.** Each of the
  three is rounded correctly, so there is one sine and one cosine of a
  number whichever way it is asked for. A pass that joined two calls of
  a system's library could not say so.
- **It pairs within a run of assignments that follow one another** and
  call nothing but mathematical functions: the sine and the cosine in
  one statement, or in statements of one run. A statement of any other
  kind ends the run, and so does a label, so the one call is never
  jumped over.
- **The angle is made of the method's own numeric locals, of constants
  and of arithmetic**, and no statement from the first of the pair to
  the last may assign one of those locals. Nothing reaches such a local
  but an assignment by its name, so the angle is the same number at
  both places. An argument is such a local once it is kept in one, *A
  scalar argument is kept in a local*, above, which is why the pass
  runs after that one.
- **Left as they stand**: an angle that is an element of an array or
  behind an address; a pair with a call of a procedure between the two,
  as a statement or inside an assignment, which may change the angle;
  the functions of a complex value, which are a formula over the
  platform's. An angle in single precision is paired as one in double
  precision is, by the function of that precision.
- **One call for both takes 0.72 to 0.87 of the two calls**, by the
  numerics library's suite on three hosted machines, 50,000 numbers
  between -10 and 10, each function compiled in full.
- **The reference sources' tests take 0.98 of their time for it**, the
  379 quick families timed in turn against the translation before it
  on one hosted machine, five rounds; the families of half a second
  and more 0.977, none more than 1.005. The translation has 394 such
  pairs, 112 of them in the main library, where 145 sines and cosines
  stand apart still.

### Trade-offs taken with the two at once

- **A statement no longer reads as the program wrote it**: a local the
  program has none of stands where `SIN(A)` did. Its name says what it
  holds, and the call is on the line above.
- **A pair further apart is not joined**: across a test, a loop or a
  call. Each would need the angle shown to be the same along every
  path between the two, which the pass does not try.

## What a procedure looks like from outside is a convention, and can be replaced

Its name, the type of a logical result and the place of a character
argument's length are asked of an `EmitConvention`, not decided in the
emitter. Fortrania's own keeps the FORTRAN name, returns a `bool` and puts
each length directly after its address, where the two read as the pair they
are; the one for `f2c` gives the lower-case name with its underscore,
returns an integer and puts all lengths after all other arguments, so that
code written against that translator's output finds what it expects. The
translation inside a procedure does not change with the convention.

## Every emitted file switches off the diagnostics it is known to raise

A faithful translation has statements that cannot be reached, variables set
and never read, variables assigned to themselves, and variables compared
with themselves, because the source has them; the last is how a program
written before the language had a function for it asks whether a value is no
number. The emitter names those four in a `#pragma` at the top of each file
and adds whatever the options list, so that a project with warnings as
errors can take the files as they are. A convention with lower-case method
names is the usual reason to list more.

## The runtime's methods are called with no name before them

Every emitted file has `using static` for the runtime's class, so what the
translation adds reads as `Assign(key, 8, name, name_len)` and stays small
beside what was translated. The options can ask for a short name instead,
`F.Assign(...)`. Inheriting the methods from a base class would read the
same, but when the runtime is compiled in as source its types are internal,
and a public class cannot derive from an internal one; nor would the emitted
class then be free to take a base of the user's. Extension methods are not
open to it either, since a pointer cannot be the value one extends. Inside
the emitted class a method of the class is found before anything a `using`
brings in, so where the program has a procedure emitted under the very name
that would be written, the runtime's method is written with the full name of
its class.

[*A character constant's address is taken as it stands*]: #a-character-constants-address-is-taken-as-it-stands
[*A named constant that is an array lies where the translation keeps its constants*]: language-90.md#a-named-constant-that-is-an-array-lies-where-the-translation-keeps-its-constants
[*A project is translated apart by the summaries of those it calls into*]: translation.md#a-project-is-translated-apart-by-the-summaries-of-those-it-calls-into
[*Measurements still to make*]: ../planned/emitted-code.md#measurements-still-to-make
[*What a unit keeps between calls lies in a block of the instance, and is a pointer inside the method*]: memory.md#what-a-unit-keeps-between-calls-lies-in-a-block-of-the-instance-and-is-a-pointer-inside-the-method
[*What is translated is set out in settings files, and the project is its own*]: translation.md#what-is-translated-is-set-out-in-settings-files-and-the-project-is-its-own
[*A format is followed as the items come*]: input-output.md#a-format-is-followed-as-the-items-come
