# FORTRAN 77: what is left

What of FORTRAN 77 is not handled yet: the list, jumps, `COMPLEX`, and text
outside ASCII. One of the parts of what is planned, which
[`PLANNED.md`](../../PLANNED.md) lists; what is built of the same is in
[`docs/design`](../design).

## Text outside ASCII is not handled yet

[*The bytes of a character value are UTF-8*][], has what is built: a
`CHARACTER` value is a run of single bytes, the bytes are taken to be
UTF-8, and a .NET `string` exists only where the runtime meets the
system. Left to do:

- **A character constant with a character outside ASCII is refused.** It
  is to be written as its UTF-8 bytes, as every other constant already
  is. Its length is then its bytes and not its characters, where the
  reference compiler counts whatever the encoding of its source file
  makes of it; that is a variance, to be written down when this is
  built. A Hollerith constant is the same, and one cut to the size of a
  number may then be cut inside a character: it would be cut by bytes,
  the warning would say so, and the comment beside it would give the
  bytes that are left.
- **Text the runtime stores to a field is cut where the field ends**, the
  command line and what else a context supplies from .NET strings:
  inside a character of several bytes as readily as between two. It is
  to be cut before such a character, with blanks after it, so that
  nothing broken is passed inward.

## FORTRAN 77 that Fortrania does not handle yet

The translator is meant to cover the whole language in the end. What the
reference sources do not use is left until the rest works, and until then
each of these is reported as unsupported and never translated by guess:

- A subroutine with alternate returns passed as an argument, or called
  through a dummy argument. `GO TO` in its three forms, the arithmetic
  `IF`, `ASSIGN`, `ERR=` and `END=`, alternate returns and the labels
  they go to are translated: [*A jump is written as a jump,
  and a label as a label*][].

- **The clock as one of what a context is made with.** A context takes
  its clock from its options, `Clock`, a `TimeProvider`, and the
  system's where the options give none. It is a service the context is
  given, as its heap and its input and output are, and belongs with
  them in the constructor, after the options, and under the name the
  platform has for it: `TimeProvider`. The time zone comes with it, so
  nothing else is needed for a program that is to see another zone.
- **`CALL SYSTEM` that asks before it runs a command.** A command is
  run where the context's `AllowsCommands` is set and refused where it
  is not, for every command alike. The context is to tell whoever
  listens, as it does at a `PAUSE`: the command, the program unit and
  the library that asks, and the answer whether it is run. With nobody
  told, the setting decides as now.
- **Who a statement is of, for those that do not say.** `STOP`, `PAUSE`
  and `CALL EXIT` give the library and the program unit; a statement on
  a unit or a file gives the program unit alone, which is what a rule
  for files takes them by; the other procedures of the compiler's
  library, the command line, the environment and the clock, give
  neither. To be given where a host is seen to need it.
- `LEN` and `INDEX` passed as arguments. Any other function of the
  language that may be passed is: [*A function of the
  language passed as an argument is a method of the runtime*][]. These two
  take character values, whose lengths a convention places.

- A Hollerith constant compared with a number, or as an operand of
  arithmetic, which the reference compiler refuses too; and one after a
  sign. Elsewhere they are translated: [*A Hollerith
  constant is a character constant that a number may take*][].
- Arithmetic on complex values in a constant expression: `PARAMETER ( Z
  = (1.0, 0.0) * 2 )` is said to be no constant expression. A complex
  constant alone, with or without a sign, is one. The arithmetic is the
  runtime's, which the translator would have to hold a second copy of.
- An intrinsic function in a constant expression, which later standards
  allow and FORTRAN 77 does not, but for those whose value is the one a
  compiler works out, which are taken: the conversions, rounding to a
  whole number, the square root, the absolute value, the largest and the
  smallest, and the functions that ask about a type. The reference
  sources have none.
- An include file that holds an executable statement or an `ENTRY`. Every
  include file of the reference sources holds declarations alone.
- A type of a size other than `INTEGER*4`, `LOGICAL*4`, `REAL*4`,
  `REAL*8`, `COMPLEX*8` and `COMPLEX*16`. The number of bytes after a
  type is no part of FORTRAN 77 and is in nearly every library; those
  six name a type the translator has and are taken as it, and any other
  is refused with its line. To come, for completeness and after what the libraries need:
  every size the platform has a type for, `INTEGER*1`, `*2` and `*8` and
  `LOGICAL*1`, `*2` and `*8`, each a second integer type through the
  arithmetic, the functions of the language, input and output and the
  check of arguments. A size the platform has none for, `REAL*16` or
  `COMPLEX*32`, stays refused. Of the eight libraries, the tests of the
  largest and the validation suite, none declares any of these: the
  one size any of them names is `COMPLEX*16`.
- **More of the small forms of Fortran 90**, taken as
  [*Small forms of later Fortran are taken where they are simple and
  change nothing*][], says. Not taken, because they are not simple, and
  left to the stage of that language: a
  `RECURSIVE` function, which
  wants `RESULT`; a value given where a variable is declared, `INTEGER
  :: N = 0`, which keeps the variable between calls; and what the C
  preprocessor does beyond its conditions.
- **`INTENT` is read and not used.** What a procedure reads and writes
  through each argument is worked out and is in the summary a library
  carries, `uses`, for every procedure, with the word or without; that
  is where it belongs, and no attribute is put on a method for it.
  Left, each when it is wanted:
  - **A warning where the two differ**: an argument declared `IN` that
    the procedure, or one it passes the argument to, stores to.
  - **The intent as declared, kept in the summary**, for a procedure
    whose source is not translated and so has nothing to be worked out
    from. That comes with the interfaces of Fortran 90.
  - **A managed layer choosing `in`, `out` or `ref`** from what was
    worked out. `out` there means stored on every way out, which an
    argument set on some ways only is not.
- Tab-form source.
- Smaller forms of what is otherwise translated: a `DATA` subscript or count that is not plain integer
  arithmetic; a character function whose length the unit that calls it
  does not fix; a concatenation of assumed length assigned to part of
  itself; and a statement function that passes a procedure on, or calls
  one its unit was passed.
- The bit functions `BTEST`, `IBCLR`, `IBITS`, `IBSET` and `ISHFTC`,
  which are not FORTRAN 77's but compilers of its time have. The
  translator knows the names and refuses the calls.
- The other functions compilers add to the language's own. To be
  surveyed in one round: which names the common compilers take, the
  error function `ERF` and `ERFC`, the bit functions above, the specific
  names for the complex type of double precision, the clock and the
  calls into the system, and which of them the libraries use. The
  platform has no error function, so that one is written here; where a
  compiler hands such a function to its C library, the digits are that
  library's and the row goes to `VARIANCES.md`, *Where a result is one
  of several*.
- A jump from the statements of one entry point into those of another,
  which comes with `GO TO`. A method per entry point cannot hold it; such a
  unit needs the form `f2c` writes, one body with every entry's arguments
  and a selector that says where to start, and a thin method per entry.
  It is refused with its line, and not built until a source has it: none
  of the eight libraries counted has an `ENTRY` at all, and the four
  units of the validation suite that have one have no jump.
- Refused besides, each by name and met in no library counted: a call
  with alternate returns of a subroutine the program does not define; a
  procedure passed as an argument that the program does not define; a
  logical argument of a statement function passed on to a procedure; a
  statement function of type `CHARACTER`, with an argument of assumed
  length, or that makes a value longer than the stack takes; entry points
  whose results differ in type, one used through the name of another; a
  concatenation with an operand of assumed length outside an assignment,
  or one assigned to part of itself; and an assumed size in a dimension
  that is not the last.

## Jumps: what is left

Built, every form the language has: [*A jump is written as
a jump, and a label as a label*][]. A `GO TO` into a block or a loop from
outside it, which the language does not allow, is refused with both
lines. Left:

- **A computed `GO TO` as a `switch`**, where a measurement shows it is
  worth it. It is a chain of tests today, which costs a comparison for
  each label before the one taken; a `switch` over the places would let
  the compiler jump by a table. Whether the just-in-time compiler
  already makes one of such a chain is not known, so the first step is
  a benchmark of a long list both ways. Built, it is a node of the
  program tree of its own, and every pass that walks statements, the
  one that keeps scalars in locals above all, has to read its selector
  and its cases.
- **Output that reads as loops** where a jump is plainly one, the last
  statement of a loop jumping to its first. Decompilers and compilers
  to stack machines have published ways of doing it; none is needed for
  the translation to be right.
- **A jump from the statements of one entry point into those of
  another** stays refused. It wants the unit written as one method that
  every entry point enters by a number, which costs every other unit
  with `ENTRY` its shape. Nothing counted has one: the libraries have
  no `ENTRY`, and the validation suite's units that have one do not
  jump.

## `COMPLEX`: what is left

Built, and checked on Windows near the largest and the smallest numbers
too: [*A complex value is one of two types of the
runtime's*][], and `VARIANCES.md`, *Where a result is one of several*.
Left:

- **Linux and FreeBSD are not measured.** There the functions of a real
  value are other libraries', and so is the reference compiler's
  library for complex values, which need not work as Windows' does. The
  same comparison says what differs.
- **A power whose exponent is no integer**, near the largest and the
  smallest numbers. It is made of `EXP` and `LOG`, which are checked;
  the product between them is not.
- **Results better than the reference compiler's are the aim after its
  digits.** The check found places where its library is not the best
  answer: e to a real number too large for the type gets an infinite
  imaginary part, and e to a value whose cosine would bring it back
  into range is infinite all the same. A setting that chooses the
  better answer belongs with *A setting for each variance from the
  reference compiler*.
- **To be measured before it is changed**: a complex value of double
  precision kept as one vector of two, where addition is one
  instruction and multiplication a few, and a complex expression
  written out by the translator as its real and imaginary parts. Each
  should give the same bits; neither is worth its weight until a
  benchmark says so.

[*A complex value is one of two types of the runtime's*]: ../design/language-77.md#a-complex-value-is-one-of-two-types-of-the-runtimes
[*A function of the language passed as an argument is a method of the runtime*]: ../design/language-77.md#a-function-of-the-language-passed-as-an-argument-is-a-method-of-the-runtime
[*A Hollerith constant is a character constant that a number may take*]: ../design/source.md#a-hollerith-constant-is-a-character-constant-that-a-number-may-take
[*A jump is written as a jump, and a label as a label*]: ../design/language-77.md#a-jump-is-written-as-a-jump-and-a-label-as-a-label
[*Small forms of later Fortran are taken where they are simple and change nothing*]: ../design/language-90.md#small-forms-of-later-fortran-are-taken-where-they-are-simple-and-change-nothing
[*The bytes of a character value are UTF-8*]: ../design/language-77.md#the-bytes-of-a-character-value-are-utf-8
