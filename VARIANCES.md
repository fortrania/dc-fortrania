# Variances

Where translated code or the runtime knowingly behaves otherwise than the
reference compiler does, for what the language leaves to a compiler.
Everywhere else the aim is the same behaviour, and a difference not listed
here is a fault. Numbers are compared in the strict arithmetic of the
runtime's kernel. Its fused arithmetic, which a process chooses, is set
against the strict and not here: [`docs/planned/optimization.md`][].

The list is the whole of them. A change that makes another adds its row in
the same change. The rows stand under the standard that has the feature
each is about, and under its area there, as the rows of
[`FEATURES.md`](FEATURES.md) do. Each has a name of its own, which a row there and a
setting to come know it by, and stands under that name: where it is met,
what the reference compiler does, what is done here, and why. The last two sections are of another kind: what a second compiler
was seen to do in the same places, and where a result is one of several
that are all right, and which is used. [`PLANNED.md`](PLANNED.md), [*A setting for each variance
from the reference compiler*][], has what is to become of the rows below: each
is to get a setting that turns the reference's behaviour back on, when a
program is met that needs it.

## Contents

- [FORTRAN 66 and before](#fortran-66-and-before)
- [FORTRAN 77](#fortran-77)
- [Extensions to FORTRAN 77 in wide use](#extensions-to-fortran-77-in-wide-use)
- [Fortran 90](#fortran-90)
- [Fortran 2008](#fortran-2008)
- [Set against a second compiler](#set-against-a-second-compiler)
- [Where a result is one of several](#where-a-result-is-one-of-several)

## FORTRAN 66 and before

### FORTRAN 66 and before: Text in numbers

| Name | Where |
|---|---|
| [`hollerith-too-long`](#hollerith-too-long) | A Hollerith constant with more characters than the number that takes it holds |
| [`hollerith-as-text-argument`](#hollerith-as-text-argument) | A Hollerith constant passed where `CHARACTER*(*)` is taken |
| [`hollerith-short-argument`](#hollerith-short-argument) | A Hollerith constant passed as numbers, with fewer characters than the procedure reads |

#### `hollerith-too-long`

- **Where:** A Hollerith constant with more characters than the number that
  takes it holds
- **The reference compiler** drops the rest and says nothing
- **Here** drops the rest and warns
- **Why:** characters lost without a word are a name that is no longer the
  name written

#### `hollerith-as-text-argument`

- **Where:** A Hollerith constant passed where `CHARACTER*(*)` is taken
- **The reference compiler** passes its address and no length, so that `LEN`
  there is whatever lay in memory, 19 for a constant of six characters
- **Here** passes its count as its length
- **Why:** the count is known, and a routine that asks for the length is given
  it

#### `hollerith-short-argument`

- **Where:** A Hollerith constant passed as numbers, with fewer characters
  than the procedure reads
- **The reference compiler** has blanks read up to a whole number of four
  bytes, and past that whatever follows the constant in memory, zeros where it
  was tried
- **Here** has blanks read, up to a whole number of eight bytes
- **Why:** a number of eight bytes is read whole too; nothing past that is
  promised by either

## FORTRAN 77

### FORTRAN 77: Source form

| Name | Where |
|---|---|
| [`source-lone-carriage-return`](#source-lone-carriage-return) | A carriage return on its own in a line of source |
| [`source-past-column-72`](#source-past-column-72) | A statement that goes on past column 72 |

#### `source-lone-carriage-return`

- **Where:** A carriage return on its own in a line of source
- **The reference compiler** takes it out wherever it stands, so that a file
  whose lines end with them alone is one line and is refused
- **Here** takes it out where the file has more line feeds than such carriage
  returns, with a warning, and ends a line at each otherwise
- **Why:** files of the systems that ended lines so are still met;
  `DESIGN.md`, [*How a file ends its lines is told from the file*][]

#### `source-past-column-72`

- **Where:** A statement that goes on past column 72
- **The reference compiler** says nothing unless asked, and reads nothing past
  the column
- **Here** reads nothing past it either, and warns, unless most lines of the
  file have something in columns 73 to 80, as a deck of numbered cards has
- **Why:** a statement cut there means something else, and nothing else tells
  of it

### FORTRAN 77: Types

| Name | Where |
|---|---|
| [`logical-operand-not-evaluated`](#logical-operand-not-evaluated) | An operand of `.AND.` or `.OR.` whose value is not needed, a function with side effects say |

#### `logical-operand-not-evaluated`

- **Where:** An operand of `.AND.` or `.OR.` whose value is not needed, a
  function with side effects say: `F(1) .AND. G(2)` where `F` gives false
- **The reference compiler** evaluates both without optimization, and only the
  first with it, from `-O1` up
- **Here** evaluates only the first, as the platform's own `&&` and `||` do
- **Why:** the language lets a compiler leave an operand unevaluated where the
  value of the whole is known without it, so a program that counts on the
  call is not portable; it is what the reference compiler does once it
  optimizes. Measured, with Intel's: [`docs/planned/optimization.md`][]

### FORTRAN 77: Storage

| Name | Where |
|---|---|
| [`common-not-aligned`](#common-not-aligned) | The variables of a common block |
| [`common-per-project`](#common-per-project) | Two libraries that name one common block |
| [`stack-many-local-arrays`](#stack-many-local-arrays) | A routine with so many small local arrays that they do not fit the stack together, two thousand of 3 KB say |

#### `common-not-aligned`

- **Where:** The variables of a common block
- **The reference compiler** puts each on a multiple of its size, leaving
  bytes unused before a number of eight bytes that follows one of four, and
  warns
- **Here** puts each straight after the one before, as the language has it
- **Why:** a unit that lays the block out with other variables, an array of
  words over two numbers, must find them where the language says; the
  reference compiler does the same when told not to align

#### `common-per-project`

- **Where:** Two libraries that name one common block
- **The reference compiler** share it, being one program
- **Here** share it where they are of one project, and each have their own
  where they are of two
- **Why:** libraries by many hands meet in a name by chance, and would write
  over each other; `PLANNED.md`, [*Common blocks: what is left*][], has how a
  wider sharing is to be said

#### `stack-many-local-arrays`

- **Where:** A routine with so many small local arrays that they do not fit
  the stack together, two thousand of 3 KB say
- **The reference compiler** keeps them all on the stack, and ends with a
  fault
- **Here** keeps a page of them on the stack and the rest in an arena of the
  context's
- **Why:** the sum is what the stack has to hold, and no one array is large

### FORTRAN 77: Control

| Name | Where |
|---|---|
| [`pause-asks-the-host`](#pause-asks-the-host) | `PAUSE` |

#### `pause-asks-the-host`

- **Where:** `PAUSE`
- **The reference compiler** writes `PAUSE` and what follows it on the error
  unit, then waits for a line from the keyboard: `go` goes on, and anything
  else, the end of the input too, ends the program with status 0
- **Here** tells whoever listens for the context's `Pausing`, and goes on only
  where the answer is to; with nobody told it ends the program, and asks at
  the keyboard as the reference compiler does only where the context uses the
  console
- **Why:** a library has no keyboard to ask at and must not hold its host; a
  host that listens is the operator the statement was written for

### FORTRAN 77: Input and output

| Name | Where |
|---|---|
| [`io-unit-not-connected`](#io-unit-not-connected) | A `READ`, `WRITE` or `ENDFILE` on a unit that is not connected |
| [`io-after-a-failure`](#io-after-a-failure) | A statement after one that failed |
| [`io-write-to-read-only`](#io-write-to-read-only) | A `WRITE` to a file that may only be read |
| [`io-lone-carriage-return`](#io-lone-carriage-return) | A carriage return with no line feed after it, in text that is read |
| [`io-console-not-connected`](#io-console-not-connected) | Units 6, 0 and 5, while no file is opened on them |
| [`io-internal-write-past-end`](#io-internal-write-past-end) | A `WRITE` to a character variable that runs past its last record |
| [`io-internal-read-past-end`](#io-internal-read-past-end) | A `READ` from a character variable whose format moves past its last record before an item |
| [`io-record-two-gigabytes`](#io-record-two-gigabytes) | An unformatted record in sequence of two gigabytes or more |
| [`io-backspace-bad-count`](#io-backspace-bad-count) | A `BACKSPACE` over an unformatted record whose count after it cannot be right |
| [`io-direct-read-past-last`](#io-direct-read-past-last) | A formatted `READ` by record number whose format moves, by a slash, past the last record |
| [`io-direct-read-unwritten`](#io-direct-read-unwritten) | A formatted `READ` by record number of a number, from a record never written, which is zeros |
| [`io-direct-write-too-long`](#io-direct-write-too-long) | A formatted `WRITE` by record number of a record longer than the unit's |
| [`io-record-cut-short`](#io-record-cut-short) | An unformatted record in sequence that the file ends in the middle of |
| [`io-write-fails-part-way`](#io-write-fails-part-way) | A formatted `WRITE` that fails part of the way through its list |
| [`io-g-near-a-limit`](#io-g-near-a-limit) | A number within a bit of a limit of `G`, a power of ten less half a unit of the last digit written |
| [`io-tl-past-last-character`](#io-tl-past-last-character) | `TL` where a character variable is read and the position has passed its last character that is no blank |
| [`io-inquire-by-another-path`](#io-inquire-by-another-path) | A file that is open by one path and asked about by another path to it, a hard link say |

#### `io-unit-not-connected`

- **Where:** A `READ`, `WRITE` or `ENDFILE` on a unit that is not connected
- **The reference compiler** connects the unit to a file it names itself,
  `fort.` and the unit number, in the working directory
- **Here** gives status 5005, the number the reference compiler has for a unit
  with no file and gives for a `BACKSPACE` of one, unless the context's
  `ImplicitOpenFileNameTemplate` names such files, `fort.{unit}` for the
  reference compiler's name; a program run on its own has that name
- **Why:** a library must not leave files where its host happens to run,
  unasked

#### `io-after-a-failure`

- **Where:** A statement after one that failed
- **The reference compiler** was seen to refuse a good `READ` of a record
  after a `WRITE` that overran another
- **Here** is not affected by the earlier failure
- **Why:** it looks like an accident of that library and not like something to
  rely on

#### `io-write-to-read-only`

- **Where:** A `WRITE` to a file that may only be read
- **The reference compiler** not measured
- **Here** gives status 13, the operating system's number for it
- **Why:** a number had to be chosen; it is to be replaced by the measured one

#### `io-lone-carriage-return`

- **Where:** A carriage return with no line feed after it, in text that is
  read
- **The reference compiler** is part of the record
- **Here** ends the record
- **Why:** a file made on any system is to be read on any other

#### `io-console-not-connected`

- **Where:** Units 6, 0 and 5, while no file is opened on them
- **The reference compiler** are the console
- **Here** write nowhere and read nothing, until the host sets them or calls
  `UseConsole`
- **Why:** the console is the program's, and a program may hold many instances

#### `io-internal-write-past-end`

- **Where:** A `WRITE` to a character variable that runs past its last record
- **The reference compiler** leaves the record it was writing as far as it had
  come, and was seen to write over the first record with what came after the
  last
- **Here** writes each record whole or not at all, and nothing past the last
- **Why:** a record is written when it is whole; what the variable holds after
  the failure is left open by the language

#### `io-internal-read-past-end`

- **Where:** A `READ` from a character variable whose format moves past its
  last record before an item
- **The reference compiler** gave status 0, and the item a value of blanks
- **Here** gives status -1, the end of the file
- **Why:** the end of the file is where the language puts it

#### `io-record-two-gigabytes`

- **Where:** An unformatted record in sequence of two gigabytes or more
- **The reference compiler** writes it in pieces, a negative count marking one
  that goes on, and reads such pieces as one record
- **Here** refuses to write one, with status 5015, and gives status 5009 for a
  negative count
- **Why:** a record is held whole in one buffer; pieces are built when a
  record that size is wanted

#### `io-backspace-bad-count`

- **Where:** A `BACKSPACE` over an unformatted record whose count after it
  cannot be right
- **The reference compiler** was seen to give status 22, the operating
  system's number for a position before the file's start
- **Here** gives status 5009, the number of a file that is not laid out as one
  written in sequence
- **Why:** the fault is the file's layout, and the number says so on every
  system

#### `io-direct-read-past-last`

- **Where:** A formatted `READ` by record number whose format moves, by a
  slash, past the last record
- **The reference compiler** gave status 0, and the items there values of
  blanks
- **Here** gives status 5002, as for a record named by number that is not
  there
- **Why:** a record that is not there is not one of blanks

#### `io-direct-read-unwritten`

- **Where:** A formatted `READ` by record number of a number, from a record
  never written, which is zeros
- **The reference compiler** gave the number 0
- **Here** gives status 5010, a value that is no number
- **Why:** bytes that are no digits are no number, here as in any other record

#### `io-direct-write-too-long`

- **Where:** A formatted `WRITE` by record number of a record longer than the
  unit's
- **The reference compiler** gives status -2, and was seen to leave what
  fitted in the file, with no blanks after it
- **Here** gives status -2 and writes nothing of the record
- **Why:** a record is written when it is whole

#### `io-record-cut-short`

- **Where:** An unformatted record in sequence that the file ends in the
  middle of
- **The reference compiler** reads what there is of it, and gives status 5017
  only for an item past the file's end
- **Here** gives status 5017 for the first item of the record
- **Why:** a record is fetched whole when its first item asks; it comes with
  records passed through a buffer

#### `io-write-fails-part-way`

- **Where:** A formatted `WRITE` that fails part of the way through its list
- **The reference compiler** has written what came before the failure, with no
  line ending
- **Here** writes nothing of the record
- **Why:** a record is written when it is whole

#### `io-g-near-a-limit`

- **Where:** A number within a bit of a limit of `G`, a power of ten less half
  a unit of the last digit written
- **The reference compiler** works the limit out in floating point, and may
  write the number on the other side of it: `1.0000` for the number of double
  precision nearest 0.999995, which is below it
- **Here** writes what the rule gives for the number's exact value, `0.99999`
- **Why:** the rule is the language's; 68 of 14,787 numbers on and beside the
  limits differ

#### `io-tl-past-last-character`

- **Where:** `TL` where a character variable is read and the position has
  passed its last character that is no blank
- **The reference compiler** counts back from that character, the blanks after
  it not counted as part of the record
- **Here** counts back from where the position is
- **Why:** the record is the variable, as long as it is declared

#### `io-inquire-by-another-path`

- **Where:** A file that is open by one path and asked about by another path
  to it, a hard link say
- **The reference compiler** takes the two for one file: an `INQUIRE` by the
  other says it is open, and on which unit
- **Here** takes them for one file too where the operating system says which
  file a name stands for and is relied on for it, and for two files, told
  apart by their full paths, anywhere else: on a file system on another
  machine but for a late share of Windows, on FAT and exFAT, and where
  `UseSystemFileIdentity` is turned off
- **Why:** a file system that is not relied on may say that two files are
  one, which is worse than taking one for two; `docs/design/files.md` has the
  rules

## Extensions to FORTRAN 77 in wide use

### Extensions to FORTRAN 77 in wide use: Procedures

| Name | Where |
|---|---|
| [`system-runs-nothing-unasked`](#system-runs-nothing-unasked) | `CALL SYSTEM` |
| [`command-line-of-the-context`](#command-line-of-the-context) | `IARGC` and `GETARG` |

#### `system-runs-nothing-unasked`

- **Where:** `CALL SYSTEM`
- **The reference compiler** has the operating system run the command
- **Here** runs nothing and gives status -1, unless the context's
  `AllowsCommands` is set
- **Why:** a library is not to start programs on its host's behalf unasked

#### `command-line-of-the-context`

- **Where:** `IARGC` and `GETARG`
- **The reference compiler** give the command line of the process
- **Here** give the command line the context was told, none unless it was told
  one
- **Why:** the process's command line is its host's, not the library's

### Extensions to FORTRAN 77 in wide use: Input and output

| Name | Where |
|---|---|
| [`io-direct-write-dollar`](#io-direct-write-dollar) | A formatted `WRITE` by record number whose format ends in `$` |
| [`io-convert-unknown-value`](#io-convert-unknown-value) | An `OPEN` whose `CONVERT` has a value that is none of the four |
| [`io-l-editing-of-a-number`](#io-l-editing-of-a-number) | A number written with `L` editing |

#### `io-direct-write-dollar`

- **Where:** A formatted `WRITE` by record number whose format ends in `$`
- **The reference compiler** was seen to write the last record of the file
  without the blanks that fill it
- **Here** fills the record with blanks, as any other
- **Why:** a record of direct access has one length

#### `io-convert-unknown-value`

- **Where:** An `OPEN` whose `CONVERT` has a value that is none of the four
- **The reference compiler** stops the program, whether or not the statement
  asks for its status
- **Here** gives status 5002, as for any other specifier's value it does not
  know
- **Why:** a library must not stop its host

#### `io-l-editing-of-a-number`

- **Where:** A number written with `L` editing
- **The reference compiler** writes it, with the option for old programs: `F`
  for a number whose bits are all zero and `T` for any other
- **Here** gives a format error
- **Why:** the language has no such thing, and a number where a logical value
  was meant is a mistake worth hearing of

## Fortran 90

### Fortran 90: Source form

| Name | Where |
|---|---|
| [`free-form-long-line`](#free-form-long-line) | A line of free form past 132 characters |
| [`free-form-blank-in-a-word`](#free-form-blank-in-a-word) | A blank inside a name, a number or a keyword of free form, `TO TAL = 1` |

#### `free-form-long-line`

- **Where:** A line of free form past 132 characters
- **The reference compiler** is refused, unless asked to take lines of any
  length
- **Here** is read to its end
- **Why:** in free form the length of a line changes nothing of what it means,
  and the standard of 2023 has lines of ten thousand characters

#### `free-form-blank-in-a-word`

- **Where:** A blank inside a name, a number or a keyword of free form, `TO
  TAL = 1`
- **The reference compiler** is refused: in free form a blank ends a word
- **Here** is taken as though the blank were not there, as fixed form has it
- **Why:** the lexer is that of fixed form still; a program the reference
  compiler takes is read the same, and one it refuses may be taken. To be
  mended with a lexer for free form

### Fortran 90: Procedures

| Name | Where |
|---|---|
| [`stack-recursive-large-array`](#stack-recursive-large-array) | A routine that calls itself with a local array too large for the stack |

#### `stack-recursive-large-array`

- **Where:** A routine that calls itself with a local array too large for the
  stack
- **The reference compiler** keeps the array on the stack at every call, and
  ends with a fault when the stack runs out; its options that move arrays off
  the stack are for arrays sized as the routine is entered, and leave this one
  where it is, as Intel's does
- **Here** takes it from an arena of the context's at every call, which the
  machine's memory ends
- **Why:** a host is ended by a stack that runs out, and cannot catch it

### Fortran 90: Modules

| Name | Where |
|---|---|
| [`module-of-one-name-in-two-projects`](#module-of-one-name-in-two-projects) | Two projects of a program that each have a module of one name |

#### `module-of-one-name-in-two-projects`

- **Where:** Two projects of a program that each have a module of one name
- **The reference compiler** has one module of a name in a program, and
  meets two by its tools, never in so many words: a `USE` takes whichever
  file of the module it finds first on its path, so a module of constants
  alone works with whichever values that was; two with a procedure of one
  name are refused by the linker where it links them into one file, and
  where each is a library loaded as the program runs, most often every call
  reaches whichever was loaded first
- **Here** each project keeps its own. A unit takes the module of its own
  project, or the one its settings import, or the only one; with two and
  nothing said, what only one has is taken from it, and a name both have is
  refused where the unit names it, as one of two modules of different names
  is. Two with a procedure of one name are refused
- **Why:** projects are translated apart, so two of them may each have a
  module of a name without ever meeting in one build; the setting `imports`
  chooses in so many words what a compiler's path chooses by its order

### Fortran 90: Input and output

| Name | Where |
|---|---|
| [`io-en-near-a-power-of-ten`](#io-en-near-a-power-of-ten) | A number within a bit of a power of ten under `EN` |
| [`io-z-of-64-bits-no-digits`](#io-z-of-64-bits-no-digits) | A number of 64 bits whose lower half is nothing, under `Z` or `O` with no digit asked for at least |

#### `io-en-near-a-power-of-ten`

- **Where:** A number within a bit of a power of ten under `EN`
- **The reference compiler** settles how many digits to work out before it
  rounds, and writes a digit less, zeros where digits ran out, or the last
  digit cut off: `9.999999E-06` for the single-precision number nearest
  0.00001 under `EN15.6`
- **Here** rounds the exact value, `10.000000E-06`
- **Why:** the number rounded is what the descriptor asks for; 30 of 13,144
  numbers on and beside the powers of ten differ

#### `io-z-of-64-bits-no-digits`

- **Where:** A number of 64 bits whose lower half is nothing, a whole number
  or the bits of one of double precision, under `Z` or `O` with no digit
  asked for at least: 4294967296 under `Z0.0`
- **The reference compiler** writes blanks, as it does for nothing at all: it
  asks whether the number is nothing of its lower half alone. Under `B` it
  writes the digits
- **Here** writes the number's digits, `100000000`
- **Why:** the language has blanks for a number that is nothing, and this one
  is not

### Fortran 90: Intrinsic procedures

| Name | Where |
|---|---|
| [`system-clock-step`](#system-clock-step) | How finely `SYSTEM_CLOCK` of a default integer counts |
| [`random-seed-byte-order`](#random-seed-byte-order) | The numbers a seed gives on a machine that keeps the most significant byte first |

#### `system-clock-step`

- **Where:** How finely `SYSTEM_CLOCK` of a default integer counts
- **The reference compiler** counts milliseconds, a thousand to the second,
  and on Windows steps by the system's timer, some fifteen milliseconds,
  where it reads the system's tick count; on other systems it steps by the
  millisecond. Of an integer of eight bytes it counts finely everywhere,
  ten million to the second on Windows and a thousand million elsewhere
- **Here** counts milliseconds, a thousand to the second, from the system's
  finest counter, and steps by the millisecond on every system; of an
  integer of eight bytes it counts a thousand million to the second on
  every system
- **Why:** the language says what is counted and not how finely. The tick
  count is cheaper to read, which was the reference compiler's reason, and
  on the systems of its day the finer counter could not always be trusted;
  a program asks the clock a few times in a run, to seed its random numbers
  or to time a part of itself, so neither holds here. A host that wants
  another clock gives the context a `FortranClock` over a `TimeProvider` of
  its own, which a program built by a compiler cannot be given

#### `random-seed-byte-order`

- **Where:** The numbers `RANDOM_NUMBER` gives after `RANDOM_SEED` puts a
  seed, on a machine that keeps the most significant byte of a number first
- **The reference compiler** takes the seed's integers into its generator
  as they lie in memory, two to a word, so that the same seed gives other
  numbers on such a machine than on one that keeps the least significant
  byte first: measured on an emulated s390x Linux
- **Here** takes them as the second kind of machine lays them, on every
  machine, so that a seed gives the same numbers wherever the translation
  runs, and the reference compiler's own on x64 and Arm
- **Why:** a seed is put to have the same numbers again, and a translation
  is to give them wherever it runs. The rest of the runtime follows the
  machine's order where a program sees the bytes, a Hollerith constant in
  an integer or a record of an unformatted file; a program sees only the
  numbers a seed gives

## Fortran 2008

### Fortran 2008: Input and output

| Name | Where |
|---|---|
| [`io-g0-more-digits-than-single`](#io-g0-more-digits-than-single) | A negative number of single precision under `G` of no width, with more digits asked for than it has |

#### `io-g0-more-digits-than-single`

- **Where:** A negative number of single precision written by `G0.d` with an
  exponent, where `d` is more than the nine digits such a number has: the
  number nearest -2.5E-10 under `G0.10`
- **The reference compiler** leaves out the zero before the point,
  `-.2499999929E-09`, for want of a place in a width it worked out for the
  nine; a positive number, and one of double precision, keep theirs
- **Here** writes the zero, `-0.2499999929E-09`, as for every other number
  under `G` of no width
- **Why:** a width of nothing is as wide as the number, so there is no place
  to be short of

## Set against a second compiler

What Intel's compiler was seen to do in the same places, for the rows
measured so far. Its status values are its own numbers throughout, so
only whether a statement fails is set side by side. Where it does what
the reference compiler does, a program may count on that behaviour; where
it does what the runtime does, the reference compiler's is the less
likely to be relied on. [`PLANNED.md`](PLANNED.md), [*A setting for each
variance from the reference compiler*][], has what this is for.

| Where | Intel's compiler | Is as |
|---|---|---|
| A statement after one that failed | is not affected by the earlier failure | here |
| A formatted `READ` by record number whose format moves past the last record | fails | here |
| A formatted `READ` by record number of a number, from a record never written | fails | here |
| A formatted `WRITE` by record number of a record longer than the unit's | fails, and writes nothing of the record | here |
| An unformatted record in sequence that the file ends in the middle of | gives the end of the file | neither |
| A `BACKSPACE` over an unformatted record whose count after it cannot be right | gives status 0 | neither |
| An `OPEN` whose `CONVERT` has a value that is none of its own | refuses to compile it, where the value is a constant | neither |
| A file reached by two paths, a hard link to it say, where it is open by one and asked about by the other | says it is not open, where the reference compiler says it is and on which unit | here |
| A statement that does not fit how its unit was opened | gives one number for nearly every such case, where the reference compiler and the runtime give two | neither |
| `PAUSE` | writes its line on the screen and not the error unit, goes on at an empty line, runs any other line as a command of the operating system and asks again, and asks without end once the input has ended | neither |
| `TL` where a character variable is read past its last character that is no blank | counts back from where the position is | here |
| A number within a bit of a power of ten under `EN` | rounds the exact value | here |
| A Hollerith constant assigned to a character variable | refuses to compile it, where the reference compiler and the translator take it for a character constant | neither |
| A Hollerith constant passed where `CHARACTER*(*)` is taken | passes no length either: `LEN` there is 0 | neither |
| `G`, the form it chooses | takes the limits FORTRAN 77 gives, powers of ten with nothing taken off, so that a number which rounds up to the next power is written with a digit more than asked, `100.` under `G10.2` for 99.95, where the reference compiler and the runtime write `0.10E+03` | neither |
| `SYSTEM_CLOCK` of a default integer, on Windows | counts ten thousand to the second, and steps by the millisecond | here, in its steps |
| `RANDOM_NUMBER` and `RANDOM_SEED` | draws from a generator of its own, whose seed is two integers, and gives the same numbers on every run where no seed is put | neither |
| An operand of `.AND.` or `.OR.` whose value is not needed | evaluates it at every setting tried, as the reference compiler does without optimization | the reference compiler |
| A number of 64 bits whose lower half is nothing, under `Z` or `O` with no digit asked for at least | writes the number's digits | here |
| A real under `G` of no width | writes no zero before the point where an exponent follows, for any number, `.2499999929E-09`; with no digits given writes seven for single precision and sixteen for double, where the reference compiler and the runtime write nine and seventeen; and writes an exponent of two digits for double precision, where they write three | neither |

The layout of a file is the same from both: the counts around an
unformatted record in sequence, a record of text by number filled with
blanks and ended by nothing, and a file of the other byte order.

## Where a result is one of several

The standard for floating-point arithmetic fixes what addition,
subtraction, multiplication, division and a square root give, to the last
bit. It fixes nothing so for a function, a sine or a hypotenuse, and
leaves a compiler free in how it puts the fixed operations together. So
two right implementations of one program may print different last digits.
Here the aim is the reference compiler's digits, without optimization,
and each row is a place where another choice was at hand, with what was
measured. None of them is a fault of either side.

Each is also a candidate for a setting: a caller may want the more
exact choice, or the faster one, over the reference compiler's digits.
None has one yet; [`PLANNED.md`](PLANNED.md), [*A setting for each variance
from the reference compiler*][], is where they are planned.

| Where | The choices | Used here | Measured |
|---|---|---|---|
| The functions of the language on real values, `EXP`, `LOG` and the rest, but those of the next two rows | each system's mathematical library, which differ from one another in the last digit | the library of the system the program runs on, which is also what the reference compiler's program calls there | of 8,604 values a library of the translated kind printed, 491 differed between Windows and Linux, 508 between Windows and FreeBSD, and 763 between Linux and FreeBSD, on every system the same as the reference compiler's. Measured while `SIN` and `COS` were among them |
| `SIN` and `COS` in double precision | each system's mathematical library; or the number rounded correctly, the nearest the type holds, which is one result on every system | rounded correctly: the routines of the CORE-MATH project, ported to the bit. The aim here is not the reference compiler's digits, which are its system's | of 50,000 numbers, each system's own sine differed from the one rounded correctly in 1 of 1,000 on Linux, 3 of 100 on Windows and on FreeBSD, and 4 of 100 on macOS on Arm, never by more than three units in the last place. The port gave the original's bits for every one of 6,330,428 of the numbers hardest to round. Not measured: the reference compiler's program itself against the port |
| `GAMMA` | each system's mathematical library, none of which rounds it correctly; or the number rounded correctly, which is one result on every system | rounded correctly in both precisions: the routines of the CORE-MATH project, ported to the bit, and held to them on the numbers hardest to round in double precision and on every number of single precision | on hosted machines the function took 0.35 to 1.56 of each system's own time for a number that is not whole, and a twentieth of it for a whole one |
| `LOG_GAMMA` | each system's mathematical library, none of which rounds it correctly; or the number rounded correctly, which is one result on every system | rounded correctly in both precisions: the routines of the CORE-MATH project, ported to the bit, and held to them on the numbers hardest to round in double precision and on every number of single precision | on hosted machines the function in double precision took from a third of each system's own time to 2.4 times it, the most next to where the function is nothing |
| `ERF` and `ERFC` | each system's mathematical library, which differ from one another, and in single precision by several units in the last place on one system the reference compiler was tried on | the routines of FreeBSD's library, ported to the bit, which have the same result on every system. In single precision the context's level of accuracy chooses: at the first level that library's routine for single precision, at every level above the function in double precision converted, which is the nearest value | against the reference compiler on FreeBSD, no bit differed in 51,170 values of double precision and 51,176 of single, at the first level. Against the reference compiler on Windows, 16 in a hundred values of `ERF` in single precision differed from the nearest value, by up to four units in the last place, and 35 in a hundred of `ERFC`, by up to five; the nearest value was the right one every time, set against quadruple precision |
| A product and a sum, `A * B + C` | two rounded steps, or one where the processor has the instruction | two steps, always | the reference compiler at `-O2`, on a system whose compiler targets such a processor, differed from itself without optimization in 6,074 of the 8,604; it is told not to, for the comparison |
| A loop over an array | one element at a time in the order written, or several at once, which for a sum changes the order and for a function calls another routine of the library | one at a time, in the order written | the same run: 162 of the 8,604 still differed with the first row's choice alone taken away |
| `ABS` of a complex value of double precision | the square root of the sum of the squares; or a hypotenuse scaled against overflow and rounded correctly, which the platform has | the first, as the reference compiler's library on Windows gives it; where a square would overflow or lose bits, the parts are scaled by a power of two first, and the result is still that library's | 361 of 4,000 pairs differed between the two in the last digit, and none between the first and the reference compiler. Of 6,000 pairs over the whole range, 3,260 of them where a square cannot be summed as it is, none differed from the reference compiler. Not measured: other systems |
| `ABS` of a complex value of single precision | worked out in single precision; or in double precision and rounded | the second, for the same reason | 337 of 4,000 differed between the two, and none between the second and the reference compiler, nor of 6,000 over the whole range |
| `SQRT`, `EXP`, `LOG`, `SIN` and `COS` of a complex value, and a power whose exponent is no integer | the system's C library for complex values, which the reference compiler calls; or the textbook formula over the functions of a real value | the formula, in the precision of the value: the platform has no way to the first | on Windows none of 3,000 values of ordinary size in each precision differed from the reference compiler for any of them, nor of 4,000 near the largest and the smallest numbers for each function, nor of 3,000 roots at the very top of each range. Two answers of that library are kept where a better one exists: e to a real number too large for the type has an infinite imaginary part, and is infinite where its cosine would bring it back into range. Not measured: a power near those numbers, and other systems |
| A complex quotient | the plain formula, which overflows where a square of the divisor's parts does; or scaling by the larger part first | scaling, as the reference compiler does in line | the same bits as the reference compiler for 4,000 quotients in each precision |
| `MATMUL` of reals | the products along the dimension the two share added one after another from nothing, as the definition has it; or in the order of the reference compiler's library, which adds several at once and is built for several kinds of processor, its program choosing one as it runs, so that its digits are the processor's | the first, which is the reference compiler's where it writes the product in line: by itself at `-O2` for a product of no more than 30 in a dimension, and for every one when told `-finline-matmul-limit=2147483647`, but a product of two arrays both given by `TRANSPOSE`, or of an array so given and an array of one dimension, either way round. Without optimization it calls its library always, and writes in line only with `-ffrontend-optimize` as well | products of four sizes, from 3 by 8 by 2 to 300 by 305 by 299, in both precisions: the library differed from the first in the last bits of 168,602 of 215,616 elements, and the build told to write them in line in none. Against the exact sum, the library came closer on average, by a factor that grew with the dimension shared: about 1.1 for 8 and 4 for 1,000. Not measured: complex values |

[*How a file ends its lines is told from the file*]: docs/design/source.md#how-a-file-ends-its-lines-is-told-from-the-file
[*A setting for each variance from the reference compiler*]: docs/planned/runtime.md#a-setting-for-each-variance-from-the-reference-compiler
[*Common blocks: what is left*]: docs/planned/memory.md#common-blocks-what-is-left
[`docs/planned/optimization.md`]: docs/planned/optimization.md
