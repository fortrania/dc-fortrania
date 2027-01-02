# FORTRAN 77, construct by construct

How each construct of FORTRAN 77 is written: numbers and character values,
loops and jumps, storage that is shared, and procedures. One of the parts of
the design, which [`DESIGN.md`](../../DESIGN.md) lists.

## A logical value is an integer in storage and a `bool` in an expression

The language gives a logical variable the room of an integer and lets the
two share storage, and programs pass arrays of one to routines that move the
other. Stored as `bool` they would not be the same size. In an expression
the natural C# type is kept, so a condition reads as written.

## An integer power multiplies, in the reference compiler's order

`X**N` with an integer `N` is repeated multiplication, and the order of the
multiplications decides the last bit. The runtime's `Pow` multiplies in the
order the reference compiler's library does, so the results agree exactly.
The exponents a program mostly writes, 2, 3 and 4, are chosen ahead of the
general loop and are each its multiplications in its order; `Pow` is written
in line, and an exponent is nearly always a constant, so only the one choice
is left where it is used. Three squares divided and added up, the reference
sources' commonest use, take a third of the time they took through the loop,
and the multiplications written out by hand take no less. A translation is
written as before, `Pow(x, 2)`, and no pass was needed. A real exponent goes
to the platform's `Math.Pow`, which may differ from another platform's in
the last place.

## The sine and the cosine are rounded correctly, the same on every system

`SIN` and `COS` of a number in either precision, and `DSIN` and `DCOS`,
are the runtime's `Sin` and `Cos`: the numerics library's routines,
ported from the CORE-MATH project, which give the number the type can
hold that is nearest the true value, for every number. `TAN` of a
number in single precision is the runtime's `Tan`, the same way. The
other functions on real values, and the tangent in double precision,
are still the platform's own, which takes them from the system's
library.

- **Why not the system's library**, which is what the reference
  compiler's program calls: each system's rounds some results the other
  way, and no two families of system agree, so a translation's last
  digit was the machine's. A result rounded correctly is one result by
  definition, whatever the machine.
- **It is also faster** than each system's own on the hosted machines it
  was timed on, in a half to nine tenths of the time; the numerics
  library's design has the figures.
- **A function passed as an argument gives the same**: `DSIN` and `DCOS`
  of [*A function of the language passed as an argument is a method of
  the runtime*](#a-function-of-the-language-passed-as-an-argument-is-a-method-of-the-runtime)
  call the same two.
- **One of constants is worked out as the program is translated**, by
  the routine the program would call: `PARAMETER ( S = SIN ( 0.5D0 ) )`,
  which a later standard allows, is the bits the program would work
  out as it runs, and the bits the reference compiler works out as it
  compiles, since both are rounded correctly. So the translator takes
  the numerics library as the runtime does. The same holds in single
  precision, of the tangent too. A function that is still a system's
  own is refused in a constant as it was: worked out on the machine
  that translates, it could differ from what the machine that runs
  would give.
- **The sine and the cosine of a complex value are not changed**: they
  are a formula over the platform's functions still, and follow when the
  hyperbolic functions they take are the library's own too.

### Trade-offs taken with a function rounded correctly

- **The translator depends on a package, where it depended on none.**
  A function of constants is worked out by the numerics library's
  routine, so the command and the build package carry that library's
  assembly beside the translator's. The other way, a copy of the
  routines in the translator, would be a second place for the bits to
  be kept the same.
- **A translation no longer writes the last digit the reference
  compiler's program writes**, where that program's library rounds the
  other way: about one sine in a thousand on Linux, and three in a
  hundred on Windows. A comparison to the bit wants the reference
  compiler's program linked with the same routines in C.
  [`VARIANCES.md`](../../VARIANCES.md) has the row.
- **A result next to nothing is a way of the numerics library's own,
  and not the routines' it is ported from.** Those settle a result by
  a bound that is a fixed share of one, so a sine or a cosine next to
  nothing, of a small angle or of one next to a multiple of a quarter
  turn, they work out the slow, exact way every time. Until the
  library had quick ways of its own for such a result, the reference
  sources' tests took up to 1.05 of the time they took with each
  system's own, and a few families that search for an angle up to
  1.46; they take 0.99 of it now, the 379 quick families timed in turn
  on one hosted machine, and none of half a second and more takes over
  1.03. What is left is an angle of two billion radians and over next
  to a multiple, where the library takes up to a fifth longer than one
  system's own and half as long again as another library rounded
  correctly. The numerics library's design has each way, whose it is,
  and how it is held.

## A `DO` loop takes one of two forms

The language fixes the number of passes before the first and leaves the
variable one step past the last value used. With an integer variable and a
step known when translating, a plain `for` with a comparison against the
limit does exactly that and is what a person would write. Otherwise the
count is worked out first, as the language defines it, and counted down.

## A type with a number of bytes after it names a type the translator has, or is refused

`REAL*8` is `DOUBLE PRECISION`, and `REAL*4`, `INTEGER*4`, `LOGICAL*4` and
`COMPLEX*8` the types they are without the number. `COMPLEX*16`, also
written `DOUBLE COMPLEX`, is the one type here that FORTRAN 77 has not. The
number is no part of that language, and the libraries of its time are full
of it. `INTEGER*8` is the whole number of 64 bits that
[language-90.md](language-90.md) has. Any other size, `INTEGER*2` or
`REAL*16`, is refused with its line:
the number was once read and dropped, which made a `REAL*8` variable single
precision without a word, and nothing translated so far had one.

## A name no statement declares takes its type from its first letter, as the unit says with `IMPLICIT` or as the language has it

`IMPLICIT DOUBLE PRECISION (A-H,O-Z)` gives the letters a type, with a
number of bytes or a length after it as a type statement has; a letter it
does not name keeps the language's own rule, an integer from I to N and a
real otherwise. It holds for every name of the unit that needs a type: a
variable, an array, a named constant, a statement function, a dummy
argument, the function the unit is and the functions it calls.

- **It counts for the whole unit wherever among the declarations it
  stands.** The language puts it before them, compilers take it after
  one as well, and a name is given its type when all of the unit's
  declarations have been read.
- **A letter is given a type once**, and a unit that says `IMPLICIT
  NONE` gives none: either is refused with its line, as the reference
  compiler refuses it.

## A complex value is one of two types of the runtime's

`COMPLEX` is `FortranComplex`, two `float`s, and `COMPLEX*16` is
`FortranDoubleComplex`, two `double`s, the real part first and nothing else,
which is the storage the language gives a complex value. A variable, an
array, an argument and a function's result of either are written as those of
any other number are, with the type's name where `float` would stand.

- **The arithmetic is the types' operators**, so `A * B` is written `a *
  b`. They are inlined, and work a product and a quotient out as the
  reference compiler does, which a test holds to its bits.
- **A complex constant is written where it is named**, as the two
  numbers given to the type's constructor: C# has no constant of such a
  type to declare. Each part is a number with or without a sign, and
  the constant is of double precision where either part is written so.
- **A conversion to or from a complex value is written out**, `z =
  (FortranDoubleComplex)x`: the types convert by name alone, so that
  nothing becomes complex, or stops being it, without the translator
  saying so. A number stored in a complex variable is its real part
  with an imaginary part of zero; a complex value stored in a number
  is its real part.
- **A complex value and one of double precision meet as a complex value
  of double precision**, which loses nothing of either. The types are
  otherwise brought together as the language has it, the later of the
  two as they are listed.
- **A complex value is made by the type's constructor and taken apart
  by the runtime's functions.** `CMPLX ( X, Y )` is `new
  FortranComplex(x, y)`, each part converted to the precision of the
  result, and `DCMPLX` the same of double precision. `AIMAG`, `CONJG`
  and `ABS` are calls, `Aimag(z)`; `REAL`, `DBLE` and `INT` are the
  conversion to a number, which gives the real part. A part and the
  size of a value of double precision are of double precision under
  the generic name too, `REAL ( Z )`, as the compilers that have the
  type give it: FORTRAN 77, which has no such type, says nothing.
- **`ABS` is the square root of the sum of the squares**, which is what
  the reference compiler's library gives on Windows, to the bit. For
  single precision it is worked out in double and rounded. For double,
  where a square would overflow or lose bits, the parts are scaled by a
  power of two first. `VARIANCES.md`, *Where a result is one of
  several*, has what else it could be.
- **A complex value and a number are both made the type they meet as
  before the operator**, `*c * (FortranComplex)(*x)`. The reference
  compiler does not multiply each part by the number: it makes a
  complex value of the number and multiplies the two, which gives
  another sign to a part that is zero, and something else than a number
  where a part is infinite. The translation does the same and gets its
  bits.
- **A complex value to an integer power is the runtime's `Pow`**, which
  multiplies in the order the reference compiler's library does: for a
  negative exponent the reciprocal of the base first, then one times
  the base, squared and multiplied in as the bits of the exponent say.
  A square is not written `z * z`, as a real one is, for the same sign
  of a zero. The reference compiler gives the same bits for an exponent
  that is a constant and for one that is a variable.
- **The mathematical functions of a complex value are the runtime's,
  written from those of a real one.** The root is the root of half the
  size and half the real part, each halved before they are added so
  that the sum overflows nowhere the root does not, with the other part
  from it; `EXP` is e
  to the real part times the cosine and the sine of the imaginary one;
  `LOG` the logarithm of the size and the angle; `SIN` and `COS` the
  products of the circular and the hyperbolic functions of the parts.
  In single precision each step is in single precision. A power whose
  exponent is no integer is e to the exponent times the logarithm of
  the base, both first made complex values of one type, so `(-4.0,
  0.0) ** 2.0` is not quite 16, in the reference compiler's program as
  here. On Windows each gave the bits of the reference compiler's
  library for 3,000 values in each precision. The real functions under
  them are the system's, so on another system the digits are that
  system's.
- **Near the largest and the smallest numbers they are the reference
  compiler's library too**, which a comparison over those ranges
  showed and partly made so: the root was first written with the sum
  halved after it was made, which overflowed at the top of the range
  and differed among the smallest numbers, and an infinite part or one
  that is zero now gives what that library gives. Two of its answers
  are kept though better ones exist, and the plan says which.
- **Under a format a complex value is two real ones**, its parts, each
  with an edit descriptor of its own, written and read. List-directed
  it is one value: the parts in parentheses with a comma between, set
  to the right of a field as wide as two real numbers and three
  characters more. A part that has an exponent is written with one
  digit more than the same number by itself, which is the reference
  compiler's doing and is kept, since a file it wrote is compared with
  one written here. Read list-directed, blanks may stand inside the
  parentheses, the record may end there, and a count before the value
  gives it that many times.
- **In `DATA` a complex constant is one value**, and a number given to
  a complex variable is its real part. **In `EQUIVALENCE` a complex
  variable is the two reals it is**, which is what programs use it
  for; it is aligned as one of its parts is. Written unformatted to a
  file of the other byte order, each part is turned round by itself.
- **What is left**: [*`COMPLEX`: what is left*][].

## A loop that ends at a labelled statement is the same loop

`DO 10 I = 1, N` runs up to and with the statement labelled 10, on every
turn, so that statement is the last of the loop's body and nothing is
written for the label itself. Loops inside one another may name one
statement: it is the innermost one's, and each of them ends there. The
statement need not be `CONTINUE`.

## A jump is written as a jump, and a label as a label

`GO TO 20` is `goto L20;`, and the statement labelled 20 has `L20: ;` before
it, an empty statement carrying the label, since C# wants a statement after
one and what follows may be a declaration or the end of a block. FORTRAN 77
lets control go to a statement of the block the jump is in or of one around
it, and never into a block from outside (ANSI X3.9-1978, 11.6.1.2 and
11.10.8), which is the rule C# has; so nothing is rewritten into loops for
the code to be right, and the compiler finds a loop made of jumps as it
finds one that is spelled.

- **A label nothing jumps to is not written.** C# warns of one, and most
  labels of a program only end a loop.
- **A jump to the last statement of the loop it is in goes to that
  statement**, which then runs and the loop turns: no `continue` is
  written, and one would skip the statement.
- **A jump to an `END IF` lands after the block**, and one to an `END DO`
  at the end of the loop's body.
- **A `DO` that names a label may end at an `END DO` that has it**, as
  Fortran 90 allows. That `END DO` is read as the `CONTINUE` it stands
  for, the last statement of the loop.
- **A jump into a block or a loop from outside is refused**, with the
  lines of the jump and of the label. Older code may have it; none of the
  libraries counted in the plan does.
- **A label is `L` and its number.** No variable is spelled so, a
  variable's name being in lower case.
- **A computed `GO TO` is its selector worked out once and a chain of
  tests**, `if (__selector1 == 1) goto L20; else if (__selector1 == 2) ...`,
  and control goes on where the selector counts to no label, as the
  language has it. A `switch` would say the same; the chain is made of
  statements every pass over the tree already reads, and the lists are
  short.
- **An arithmetic `IF` is its value worked out once and tested against
  zero**: below it, equal to it, and otherwise, which is also where a
  value that is no number goes, as in the reference compiler's program.
  Where two of the three labels are one, one test is written.
- **`ASSIGN 10 TO K` gives `K` the number 10, and `GO TO K` tests `K`
  against each label it may hold**: those the statement lists, or, where
  it lists none, every label an `ASSIGN` of the unit gives that variable.
  The language says only that the variable then holds no number a program
  may use, so any number that tells the labels apart would serve, and the
  label's own reads best beside the source. A label of a statement that
  cannot be jumped to may be assigned, since a variable so given may name
  a format; only the jump is held to where it may land.
- **`ERR=` and `END=` on a statement of input or output are a test of
  what the statement gave back.** Its status is kept, given to `IOSTAT`
  where the statement has one, and tested: above zero goes to the label
  of `ERR=`, below zero to that of `END=`. What neither answers for ends
  the program as it would without them, unless `IOSTAT` has it.
- **A subroutine with alternate returns gives back a number, and its
  caller tests it.** `SUBROUTINE CHECK ( X, *, * )` is a method that
  returns `int` and has no parameter for an asterisk; `RETURN 2` is
  `return 2;`, and a plain `RETURN` or the end of the subroutine `return
  0;`. `CALL CHECK ( X, *10, *20 )` keeps what came back and jumps to the
  first label for 1 and to the second for 2; any other number goes on,
  which is what the language says of one that counts to no label. Every
  entry of such a unit gives a number back, one that takes no label too,
  since they are one body of statements. What crosses program units is
  how many alternate returns a procedure takes, which a summary holds
  only where there are some, so the summaries written before have not
  changed. A subroutine with alternate returns is not passed as an
  argument: the pointer it would be called through has no place for the
  number.
- **Measured against the reference compiler**: MINPACK, whose 23 routines
  are loops that end at labels and jumps and nothing else new, translates,
  compiles without a warning, and solves a least-squares problem and a
  system of equations to the reference compiler's digits, every one.
  EISPACK, 75 routines with computed jumps and arithmetic `IF`s among
  them, does the same for the eigenvalues and vectors of a symmetric
  matrix and the eigenvalues of a general one.

## A character value is an address and a length

There is no string object and no terminator: a variable is so many bytes, an
array of them is those end to end, a substring is an address further in with
a shorter length, and a constant is the address of a `u8` literal, which the
compiler keeps in the assembly where nothing moves it. So taking a substring
or an element costs an addition and passing one costs two arguments, and
nothing is copied or allocated until an assignment copies. Assignment and
comparison are calls to the runtime, which pads the shorter with blanks as
the language defines. A dummy argument takes its length from the caller even
when its declaration fixes it, because the caller cannot know which it is.

Two other forms were measured and not taken. An assignment whose lengths
the translator knows could be a copy written in place of the call: it came
to the same time at 8 and at 20 bytes, the compiler carrying the constants
through the call by itself, and the call is what reads as the FORTRAN
does. One character assigned to one is the exception, and is a store. A
test of equality that does not find the order of the two was first
measured as no faster and left, and was taken later, when it was measured
again on values that differ early: `emitted-code.md`, [*Equality of
character values is tested as equality*][] and [*A short character value
is assigned without the framework*][]. And a copy for two values known
not to overlap, which need not look which way to go: against the
runtime's own copy it was level at 4 bytes, 5% ahead at 8, 7% behind at
20 and 32 and 13% behind at 100, and it would copy wrongly the day two
values did overlap.

## A character value that is made needs a place, and gets the cheapest that is right

Concatenation and a character function's result are values that were not
there before. Joined in an assignment, the pieces are copied straight into
the variable assigned to, one after another, and nothing is copied twice.
That would go wrong where a piece is part of that same variable, since what
is written first would be read afterwards; the emitter sees that by the
variable's name, and then joins elsewhere first. Anywhere else, as an
argument or in a comparison, the value lies in a local of the method set
aside for it. Such a local is as long as the value can be at most, which is
known when translating for everything but a dummy argument of assumed
length, and FORTRAN 77 does not allow one of those in a concatenation
outside an assignment. Fortran 90 does, and such a value is joined in
memory taken for it: [language-90.md](language-90.md), under *Text
joined of pieces whose length is known only as the program runs is joined
before its statement, in such memory*. The locals are declared once at the top of the method
and used again from statement to statement, so a loop does not grow the
stack. One of more than 4,096 bytes is too large for it, as a local array of
that size is, and lies where those do: a program that joins its whole
command line with a message, a text of thousands of characters, does so in
the arena. Only a statement function is refused such a value, which has the
stack alone. A character function is handed the place for its result, of the
length the calling unit declares for it, and gives the address back, which
makes a reference to it a value like any other.

## The bytes of a character value are UTF-8

A `CHARACTER` value is a run of single bytes of a fixed length, and
translated code works on runs of bytes. ASCII is already valid UTF-8 and no
character of several bytes contains an ASCII byte, so a program's own
parsing is unaffected, and text it does not inspect passes through intact. A
.NET `string` exists only where the runtime meets the system: the name of a
file it opens, the command line, the text of an exception. Nothing on a
computation path converts to or from UTF-16, and every length is in bytes.
[*Text outside ASCII is not handled yet*][], has what is not built
of it.

## Variables that share storage are pointers into one run of bytes

`EQUIVALENCE` says that two variables, or elements of them, begin at the
same byte. The emitter gathers the variables that share, directly or through
one another, works out where each begins in bytes from the start of the set,
and declares each as a pointer to its place, of its own type. The set lies
in the unit's block when any of its variables is kept between calls, and is
taken for the call otherwise, as an array of its size is. Nothing converts:
a number read through a variable of another type shows the other type's
bytes, in the order the machine keeps them, which is what the language says
and what programs use it for. A variable may begin where its own type would
not be aligned; x64 and ARM64 read it all the same, and 32-bit ARM may not,
as `docs/rules/portability.md` has it under *Alignment*. Two lists that put
one variable in two places are an error in the source, found here because
this is where places are worked out.

## An entry point is a method of its own

A unit with `ENTRY` statements has several ways in, and is commonly one
routine holding saved variables with an operation per entry. Each entry
point, the unit's own heading included, becomes a method that takes that
entry's dummy arguments and holds the statements control passes through from
there, as `EntryLayout` gives them. Kept variables are shared through the
unit's block. Other locals belong to each method, since the language does
not keep them between calls. In a function the results of all entry points
are one variable under several names, so each of those names is the result
of the method it is written in; results of different types, one stored
through the name of another, are refused. Where control runs on from one
entry point into the next, the first method holds the statements of both:
the same statement is then written twice, and no call stands in for running
on, because a call would give the second its own locals. The form `f2c`
writes, one body with every entry's arguments and a selector, is always
correct too, and was not chosen because every call then passes every entry's
arguments.

## A method declares only what its statements name

A method for one entry point names few of its unit's variables, and a local
array it does not name would still be taken from the stack on every call; a
method that names no kept variable does not ask for the unit's block. The
same holds for a unit with one way in. The language forbids an entry's
statements to name a dummy argument of another entry, since nothing was
passed for it, and programs do it all the same in branches never taken. The
method declares such a name as a local holding zero or blanks, an array with
one element and text of assumed length one character, so that the statement
does something harmless where the original would follow an address nobody
set.

## A statement function is a local function that captures nothing

It is written in each method that refers to it. Its own arguments are passed
by value, a character one as the address of its first byte, since an
expression can only read them. Where its expression names a variable of the
unit, that variable is passed as well, under its own name and in the form
the method has it, a value or an address, so that the expression reads the
same inside the function as outside. C# would let the function use the
method's variable directly, and would then keep that variable in memory for
the whole method and not in a register, which is the wrong trade for a
function called from a loop. A function that calls no procedure of the
program is declared `static`, and the compiler then refuses a capture
written by mistake. Not translated yet are a statement function of type
`CHARACTER`, an argument of assumed length, and a logical argument passed on
to a procedure.

## A procedure is passed as its address and what it belongs to

C# gives no address of an instance method, so the unit that passes a
procedure of the program has a static forwarder to it in its own file, and
passes two values, as a text is its address and its length: the forwarder's
address, and the library that has the procedure. The forwarder takes that
object first and then the procedure's arguments, and calls the procedure on
it. A unit that is passed a procedure has a parameter for each, the second
named for the first, `udstep` and `udstep_target`, and calls through the
pointer with what came with it in front.

- **Nothing is allocated, and nothing is looked up.** A delegate over an
  instance method would be made on every pass. The forwarder was given the
  context in front, and asked it for the procedure's library, one load
  from a list; it is given the library now, which costs nothing and
  reaches the instance that passed the procedure, where a context has two
  of a class.
- **It is an `object`, since whoever calls through the pointer cannot know
  whose it is**: the procedure passed may belong to another library than
  the one that calls it, a routine of the program's own handed to a
  routine of the library it uses. The forwarder knows, and takes it as
  its library without a check, `Unsafe.As`: a forwarder is private to the
  translation, which always passes it with the library it is of, so a
  wrong object there is a fault of the translator's and not of a
  program's.
- **A host passes a method of its own with any object**, which the method
  is given first: its own state, the context, a delegate that a layer
  above it calls. A layer that takes procedures of another form, a
  pointer with nothing in front as a C program has it, passes a method of
  its own with that pointer wrapped as its object.
- **A procedure is passed on with the object it came with.** A host's
  method that is itself given a procedure, as a routine that says whether
  a function passed to it is decreasing is, has both, and calls or passes
  on the one with the other; nothing checks that it does.
- **Measured**, `ProcedureArgumentTrials`: a call through the pointer
  takes 0.87 of what it took where the forwarder only calls, and 0.95 to
  0.98 with the copy of the arena a forwarder opens, which is most of
  the call. Neither is a finding by the rule for one; it is not slower.
  The reference sources' test program runs as fast as it did, 462.7 s
  summed over its families against 462.6 s, the mean of three runs each.

A forwarder still opens a copy of the arena around the call, since the
procedure may call back into a library whose chain of calls is still
running. A host's method that calls back into a library does the same, on
the context it knows.

## The pointer is typed where the unit calls it, and `void*` where it does not

The language checks nothing about a procedure argument, and a unit that only
passes one on says nothing of what it takes, not even whether it is a
subroutine. So a unit's summary records, for each dummy procedure, the shape
its own calls show, `ProcedureShape`, and the parameter has that type; a
caller in C# then gets a compile error for a method of the wrong shape.
Where the unit never calls it, or two of its calls take it differently, the
parameter is `void*` and is cast at each call. A pointer is likewise cast
wherever it goes from one of these forms to another. The casts exist for the
compiler alone: nothing is checked when the program runs, and a procedure of
the wrong shape does there what it does in FORTRAN. Not translated yet is a
procedure passed that the program does not define.

## A function of the language passed as an argument is a method of the runtime

The language lets a program pass one under its specific name, `SIN` or
`DSQRT` or `IABS`, and not one that converts a type, compares character
values, or takes any number of arguments. A passed procedure is the address
of a static method and what it belongs to; the runtime's
`FortranSpecificFunctions` has such a method for each name, which gives what
the function gives where a program refers to it, and the unit passes that
with its own library for what it belongs to, which the method does not look
at.

## A main program is a method that takes nothing

It is emitted like a subroutine, under the program's name, or `MAIN` where
the source gives it none. What starts it is not the translated code's
business: a host calls the method, and a project scaffolded as a program
gets a `Main` that does.

[*Text outside ASCII is not handled yet*]: ../planned/language-77.md#text-outside-ascii-is-not-handled-yet
[*`COMPLEX`: what is left*]: ../planned/language-77.md#complex-what-is-left
[*Equality of character values is tested as equality*]: emitted-code.md#equality-of-character-values-is-tested-as-equality
[*A short character value is assigned without the framework*]: emitted-code.md#a-short-character-value-is-assigned-without-the-framework
