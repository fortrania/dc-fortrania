# Input and output

How the statements of input and output are written and what the runtime does
for them: formats, numbers as text, records and the console. One of the
parts of the design, which [`DESIGN.md`](../../DESIGN.md) lists.

## A `FORMAT` statement is its text, given to the statement that names its label

`WRITE (6, 100) X` with `100 FORMAT ( F10.5 )` is written as `WRITE (6, '(
F10.5 )') X` would be: the runtime is handed the format as characters and
reads it there, so a format in a statement of its own and one in a character
constant are one thing to it. The `FORMAT` statement leaves no statement
behind, and its label is no place a jump can go.

- **It is told from its text, before the lexer reads it.** What stands
  in a format is not made of the language's tokens: after a count and an
  `H` any character may follow, a blank counts there, and an apostrophe
  need not have a partner. The statement is one where its text is
  `FORMAT`, a list in parentheses and nothing more; `FORMAT ( 2 ) = 5`,
  an element of an array of that name, has something after its
  parenthesis and stays an assignment.
- **The text is kept as written**, blanks and all, for the same reason.
- **Text between quotation marks** is taken as text between apostrophes
  is. FORTRAN 77 has apostrophes alone; every compiler takes both, and
  the validation suite in the form it is distributed in today has
  little else.

## An input or output statement is calls on the program's `FortranIOContext`

The translated code knows a file as FORTRAN does, by a name when it opens it
and by a unit number afterwards; what is behind a unit is the runtime's
alone. `OPEN`, `CLOSE`, `INQUIRE` and `REWIND` are one call each, with the
specifiers the statement gives passed by name and the rest left out. A
`READ` or `WRITE` is a call that begins it, one for each item of its list,
and one that ends it, so that an implied loop in the list is an ordinary
loop around the item's call. Each statement gives a status. It is stored
where `IOSTAT` says, and where the statement has none it goes to `Require`,
which throws for anything but zero: FORTRAN ends the program there, and a
library must not.

## A formatted `WRITE` to a unit is a value its method holds

The call that begins it gives the statement, a value of a type of the
runtime kept in a local of the method; the calls for its items and the one
that ends it are made on that local, and no longer on the context.

- **A statement begun while it is not ended has one of its own.** A
  function of the list that writes a number into a character variable, or
  reads one, or writes another unit, changes nothing of the statement it
  was called from, which goes on where it was. The language allows the
  first two since Fortran 2003 and a statement on another unit since
  Fortran 2008, and both compilers looked at run them. They hold a
  statement the same way: one keeps its description in the caller's own
  storage and gives it to every call, the other gives back a handle
  from the call that begins it.
- **What the statement holds is what one statement is at**: its unit, its
  place in the format, its record so far and the column, the scale, the
  sign, whether it advances, and its status. What is the unit's stays the
  unit's, where it is in its file and whether its record is open, and the
  formats as they were read last stay the context's, since no statement
  changes them.
- **Its record and its place in the format are in memory kept for the
  next statement**, taken as it begins and given back as it ends. One
  that is left unfinished gives none back, and what it had is then
  nobody's.
- **It is not to be copied**: a copy would go on from where the statement
  was when it was made. The type cannot be kept anywhere but in a local,
  and the translator writes it nowhere else.
- **It costs nothing that was measured**: a statement of four items to a
  file in memory took the same time and the same memory either way, on
  one machine.
- **A formatted `READ` from a unit is one too**, of a type of its own,
  so that a call for reading cannot be made on a statement that writes.
  It reads its first record as it begins. The unit's own reading of a
  line leaves the record with the context, and the reader takes what was
  read for itself.
- **A list-directed `WRITE` or `PRINT` to a unit is one too**, of a type
  of its own, which has no format to follow: it keeps its record so far
  and whether what it wrote last was text, which is what decides the
  blank before the next value.
- **A list-directed `READ` from a unit is one as well**, with the value
  it read last, a count of how often that value is still to be given,
  and whether a slash has ended the list.
- **A statement on a character variable is the same four types**, begun
  with the variable's address, the length of a record and how many
  records there are, in the unit's place. Which record comes next is the
  statement's own, a small value beside its other state. What it writes
  goes to the variable as a record ends, with blanks after it; what it
  reads is a copy of the record, in memory kept for the next statement.
  So a function that writes a number into text may call itself from the
  list of that very statement.
- **An unformatted statement is one of two more types**, a reader and a
  writer, for records in sequence and by number alike. The writer puts
  the bytes of its items together in memory kept for the next
  statement, as large as it grew, and the record goes to the file as
  the statement ends; the reader finds its record as it begins and
  reads it at its first item, straight into the item where that is the
  whole record.
- **A formatted statement that names a record by `REC=` is the formatted
  reader or writer again**, begun with the record's number. Where its
  next record begins in the file is the statement's own, a small value
  beside its other state, as the next record of a character variable
  is.
- **A record goes to a unit by one method of the context**, whichever
  statement wrote it, which ends the line or leaves it open and notes on
  the unit what the next statement has to know; **and comes from one by
  one method**, which gives the statement what was read.
- **A format is followed in one place**, by a value that says where a
  statement is in its format and gives it the parts it has to act on,
  one at a time: one that takes a value of the list, or a blank, a
  position, a sign, a slash, a scale, a constant. It acts on none
  itself, since what those do differs between reading and writing. Each
  formatted statement has one.
- **Every `READ` and `WRITE` is such a value**, and the context keeps
  nothing of a statement: it has the units, the formats read last, the
  memory statements take and give back, and what went wrong last.
  The runtime's own tests begin statements as translated code does.
- **A statement on a unit that has one not ended** is the next
  section's.

## A statement on a unit that has one not ended is refused, by a note that does not outlive the call scope it began in

The language forbids a data transfer statement on a unit while another
is being executed on it, a function in a `WRITE`'s list that writes to
the same unit, and the reference compiler refuses the inner one with a
status and lets the outer go on. So does the runtime, with the same
status, 5021. A unit notes the data transfer in progress on it, its
active transfer, as a `READ` or a `WRITE` begins, and the note is taken
off as the statement ends.

**The note says which call scope its statement began in**, and a note
of a scope that is entered no longer is no note. A statement can be
left unfinished only by an exception, a failure of the runtime's or of
a host's own code, and translated code catches nothing: such an
exception passes out through the call scope the statement began in.
That the scope is left is then all that needs knowing, and nothing is
set right when a statement is left. The reference compiler does nothing
for this case: a unit left so refuses every statement after.
`runtime.md`, [*A call from outside runs in a call scope, which a
context enters for a procedure in one way*][], has the call scope.

- **The input and output's context is told of a call scope that
  follows data transfer**, as it is entered and as it is left. Each has
  a number no other has had, kept at its depth, so a note stands while
  its depth is entered and holds its number. It is told of no other: a
  call scope that has a copy of the arena alone is nothing to it.
- **A statement begun in no call scope is not noted**, and such a unit
  refuses none: nothing would tell when it was left unfinished. The
  runtime's own callers, a host and the tests, begin statements so.
- **A routine that itself holds a `READ` or a `WRITE` on a unit asks
  for the feature**, `UnitDataTransfer`: the procedure as the program
  calls it is a small method that asks the context whether it needs a
  call scope, and goes on through `_NAME_scoped`, which enters one and
  leaves it in a `finally`, or straight on. The `try` is in that method
  and not in the one that holds the routine's loops.
  - **A routine that holds none stays as it was**, one plain method
    where it has no buffers. What it calls sees to itself: a routine
    that writes, called in no call scope, enters its own. A `STOP` with
    a code is a statement, on the error unit; one on a character
    variable has no unit and is none.
  - **The same wherever the context keeps a procedure's buffers.** A
    routine with buffers in the arena and a statement has one method
    that enters a scope with both features, and in a context that chose
    the stack the arena's is never asked for.
  - **A core does not pass the method that asks by.** A core calls the
    core of a procedure whose only feature is the arena's, and a core
    may run in a call scope that follows no data transfer, under a
    routine that holds no statement; so a procedure that holds a
    statement is always called by its name.
- **A host's method that catches what a routine it called threw, inside
  a statement's list, and goes on** leaves no unit refusing where the
  method was reached through a procedure argument: the call suspended
  the scope, the routine had one of its own, and the statement left is
  over with it. Where the runtime itself called the host's code, a
  writer or a stream, the scope is suspended as well, and the routine
  has a call scope of its own in the same way:
  `runtime.md`, [*A call from outside runs in a call scope, which a
  context enters for a procedure in one way*][].
- **Tried and not taken**, each in a program of its own:
  - **Where the statement's value lies on the stack.** A statement that
    is deeper than the note is inside it, and one that is not has seen
    the stack unwound past it; but a statement begun deeper after one
    was left is refused wrongly. With a number read back from where the
    noted statement was, 333 of 2,000 statements begun at one random
    depth after one left at another were refused wrongly: what a
    statement held stays on the stack after it.
  - **A `try` and `finally` around every statement.** Right by its
    making. One turn of a loop of sums in the same method took 6% to
    17% longer for it, though the statement beside the loop never ran;
    measured on one machine, whose runs differ by more than that
    between themselves, so the figure is a direction and no more.
  - **The arena's own entry**, which a routine with buffers has. A call
    from outside through it took some 70 to 90 ns more than a plain
    call, and through a count alone, as the following of data transfer
    is, 11 to 15
    ns, on the same machine: a routine that holds a statement and has
    no buffers is to pay the second.

## A statement that names a unit or a file says which program unit it is in

For every program unit the translator emits a class, which holds the one
instance there is of it, and the statement's call passes that instance
first: `OPEN`, `CLOSE`, `INQUIRE`, `REWIND`, `BACKSPACE`, and the call that
begins a `READ` or a `WRITE`.

    public static partial class ProgramUnits
    {
        public sealed class RECS : FortranProgramUnit { public static readonly RECS Value = new(); private RECS() { } }
    }
    ...
    ios = _io.Open(ProgramUnits.RECS.Value, unit, file: new(name, name_len));

The runtime notes it, `FortranIOContext.CurrentProgramUnit`, and reads it
nowhere, since it is to serve any program. It is for whoever the
statement reaches outside the runtime, a host's file or its log:

- **An `OPEN` that fails with `IOSTAT` throws nothing**, so there is no
  stack to say where it was.
- **A scratch file has no name**, and what tells two apart is who opened
  each.
- **Who reads a file is often not who opened it**, so the call that
  begins a transfer says it again.

What the class is, and what was left out:

- **The instance is the description.** It is a `FortranProgramUnit`, and
  says its name and its library of itself, so nothing is looked up to
  learn what a statement passed, and the compiler refuses anything that
  is no program unit. What more comes to be said of a unit is a member
  of the class, and no call changes for it.
- **It is made when its class is first used**, by the class, and never
  again: a unit no statement of which is reached makes none, and no
  method gives all of a library's their values at once.
- **Every program unit has a class**, whether or not it reads or writes,
  and they are public, nested in the library's class under
  `ProgramUnits`. A host names a program unit by it,
  `Library.ProgramUnits.RECS.Value`, which the compiler checks and which
  stops compiling when a later version of a library has no such unit,
  where a name in a string would go on comparing unequal. Were only the
  units that read or write to have one, a `WRITE` added to a unit would
  add a public type, and one taken out would take a type away, which is a
  break to whoever named it.
- **It is named as the method the unit's own heading became**, so it is
  what a stack trace shows, also where a translation's settings name
  methods otherwise than FORTRAN does. It cannot be nested in the
  library's class directly, where the method has that name. A unit with
  `ENTRY` statements has one, and so has a unit written for several
  platforms, in the file of the methods that choose between its variants.
- **`FortranLibraryInfo.ProgramUnits` lists a library's**, by looking at what
  is nested in its class, so nothing is searched.
- **It says nothing of which program is running.** The instance is the
  same for every context; the context is known to the runtime already,
  since the call is made on the context's own `FortranIOContext`.
- **No call for an item and none that ends a statement carries it**, and
  no statement on a character variable, which reaches no file.
- **No line of the source.** A line in the emitted calls would change
  every file that opens something whenever the source above it moved,
  and a debugger has it.
- **Not the stack.** A frame gives the method and never the instance,
  costs some tens of microseconds, names the caller where a small unit
  was inlined, and may have no names in a program compiled ahead of time.
- **Not the platform's own description of a method.** A unit with `ENTRY`
  statements is several methods, the description cannot hold what is
  FORTRAN's, and it lets its holder call the method.

## It costs a read nothing that can be measured

`ProgramUnitTrials` reads a record of 1024 bytes whole from a file in
memory, the shortest path a read has, 60 to 160 ns on the machine it was run
on. The runtime has no read without the program unit to set against it, so
the same work is done once more: the store alone gave a ratio of 1.00 to
1.04, and a whole further call that stores 1.05 to 1.07. A record read from
disk was measured at some 15 µs.

**How a call is told was measured five ways**, in
`ProgramUnitPassingTrials`, each against an object held in a static
field of the calling class, which is the least a call can be given:

| The call is given | Ratio | |
|---|---|---|
| the instance a class of the unit's own holds | 1.06 to 1.09 | slower, under a nanosecond a statement |
| the type of such a class, as an argument | 0.98 to 1.00 | same |
| the type as its type argument | 1.52 to 1.67 | slower, some 3 to 8 ns a statement |
| the type as the type argument of a method written into its caller, which passes it on as an argument | 0.98 to 0.99 | same |

- **The instance is read from another class's field on each call**, in
  code compiled once and without tiers, as the benchmarks' is: the
  class may not have been used yet when the caller is compiled. Compiled
  in tiers, which is the default, the field of a class already used is a
  constant; that was not measured.
- **A method with a type argument is compiled once for every class it
  may be given**, so that thousands of classes do not make thousands of
  copies of it. In that one copy the type is not known, and is looked up
  on each call from what the caller hands over unseen. That the class is
  sealed, and that the call is to no virtual method, change nothing:
  both are about which method is called, and the cost is inside it.
- **A struct for the class would be compiled for each by itself**, with
  its type a constant in each copy and nothing looked up: one copy of
  every one of the twelve calls for every program unit, which is the
  greater cost by far.
- **A method small enough to be written into its caller loses nothing**,
  since the caller knows the type: the last row. It costs twelve more
  methods, and the lookup wherever code is not optimized, a build for
  debugging and a method's first calls.

## A class that holds its own instance was taken from nine ways to hold what a unit is

The first built was an object for each unit that reads or writes, in a
static field of the library's class. Each way was measured in a program of
3000 units written out by a script, built by itself beside one with none,
and run in a process of its own several times; the figures are what a way
adds, the least of five or seven runs on a machine that is not steady:

| For 3000 units | The file, a unit | The managed heap | The process's own memory | First use of all |
|---|--:|--:|--:|--:|
| an object each, in a static field of the library's class | 49 bytes | 150 KB, at once | 13.7 MB, at once | some 75 ms, at once |
| a nested class each, holding such an object | 89 | 145 KB | 0.7 MB | 380 ms |
| a class each, holding its own instance | 91 | 120 KB | 0.4 MB | 950 ms |
| a type with a type argument each, holding an object | 126 to 146 | 240 KB | 0.9 MB | up to 1 s |
| one array, from the names each by `nameof` | 33 | 120 KB, at once | 6 to 10 MB, at once | not measured |
| one array, from the names as one run of bytes | 16 | 216 KB, at once | 0.8 MB, at once | 100 ms |
| an empty static class each, by its type | 27 | none | 0.2 MB | 20 ms |
| a sealed class with an interface, by its type | 53 | none | 0.2 MB | 140 ms |
| the same, as the call's type argument | 53 | 95 KB | 0.4 MB | 180 ms |

- **What gives thousands of fields their values is one method**, and
  compiling it took the 13.7 MB, which is not given back and is the same
  whether one unit is used or all. An array filled from a list of names
  is the same method made shorter.
- **A struct in place of the object changes none of it:** the objects are
  the 150 KB, and the method is the megabytes.
- **A class that makes its own instance has a method of its own**, small,
  and run when the class is first used: no megabytes, 40 bytes of heap
  for a unit that is used, and 0.2 to 0.3 ms for its first use on this
  machine, which is the most any way costs there.
- **A class that is only named makes nothing**, and is the least in every
  column. It is passed as a type, which the compiler does not tell from
  any other type, and what it says is read by looking the type up.
- **What a statement costs differed between the ways by less than runs
  of one of them differed**, in that program; the benchmark above is what
  tells them apart.

The class that holds its own instance is taken for what the instance is:
a value of the runtime's own type, checked where it is passed, that says
what it is with nothing looked up and can come to say more. It is paid
for at a unit's first use, once, and by under a nanosecond a statement
where code is compiled without tiers. At the 141 units of the reference
sources that read or write, no way differed from another by anything that
showed. `TODO.md` has the entry for looking at the first use again where
a library has thousands of them.

## The status values are the reference compiler's

The sources test only whether a status is zero, negative or positive, but
they print the number in their messages, so the runtime gives the number the
reference compiler gives for the same failure, each one measured: the
operating system's for a file that is missing or already there, and the
compiler library's own from 5001 on. A statement that does not fit how its
unit was opened gives one of two: 5001 where it has what the unit cannot
take, a format or none, or a record number, and 5003 where it lacks the
record number direct access needs. A statement on a unit that has no file
gives 5005, whichever statement it is.

## Where the runtime behaves otherwise than the reference compiler, it is on purpose and it is written down

[`VARIANCES.md`](../../VARIANCES.md) lists every such place, with what the
reference compiler does, what the runtime does and why; a new one is added
there in the change that makes it.

## The call that begins a transfer is named for whether it has a format, and takes its record by name

A `READ` or a `WRITE` has a format, an asterisk for one, or none, and
names its record by `REC` or does not, and the translator sees both in the
statement. So there are three names for each direction,
`BeginFormattedRead`, `BeginListRead` and `BeginUnformattedRead`, and
`BeginFormattedWrite`, `BeginListWrite` and `BeginUnformattedWrite` beside
them, and the record is an argument given by name:
`BeginUnformattedRead(unit, u, record: n)`. A statement without `REC` is
then the same call without that argument, and no name more. A statement on
a character variable is the same call again with the variable in the
unit's place. The reference sources use two of them most, formatted
without a record and unformatted with one.

## An unformatted item says in what size its bytes would be turned round

The call for an item gives an address and a count of bytes, by which an
array of four 8-byte values and one of eight 4-byte values are alike. A file
written on a machine of the other byte order is read by turning each value
round, so the call says a third thing, which the translator knows from the
item's type: 1 for `CHARACTER`, which is left as it is, and the size of an
element for a number. It was passed before the runtime read it, so that such
a file could be served without a translation being made again; *An
unformatted file of the other byte order is read and written*, below, has
what reads it.

**What that costs was measured between two builds of the runtime**, the
one before and the one with it, each with a small program of its own in
one process, in pairs as the benchmarks are, and with the build before
set against a second copy of itself for what a pair shows of nothing:

| A statement that reads, from a file in memory | With it, over before | Before, over before |
|---|---|---|
| a record whole, 1024 bytes | 0.95, 0.98, 1.03 | 0.89, 0.99, 1.02 |
| a record as eight items of 8 bytes | 1.07, 1.11, 1.13 | 0.98, 1.04, 1.05 |

A record read whole is no slower. One taken apart into eight items is
some 5% slower than the copies differ by, which over eight items and a
statement of 150 to 400 ns is about a nanosecond an item. That is paid
for a file being served without a translation made again, and is small
beside a record read from disk, measured at some 15 µs. The two programs
and what paired them were written for this and are kept nowhere; the
benchmark tool has no way yet to set one build against another.

## A record read by number is one read from the file

Direct access divides a file into records of the length `OPEN` gives, and a
statement names its record. Reading fetches the record once, into a buffer
the statement holds, and copies each item out; an item that is the whole
record is read straight to where it goes. Writing puts the items together in
the buffer, zeros where they do not fill it, and writes the record when the
statement ends, so a statement that fails writes nothing. Bytes are copied
as they are, in the machine's order. What the unit of `RECL` is the language
leaves to the compiler: bytes here by default, as in the reference compiler,
and a property of `FortranIOContext` for the compilers that count words.

## A record in sequence has its length before it and after it

A unit opened unformatted and not for direct access holds records of any
length, one after another, and FORTRAN leaves how they are told apart to the
compiler. The reference compiler writes a signed count of 4 bytes, the
record, and the count again, in the machine's byte order, and the compilers
in use beside it write the same, so that is what the runtime writes and
reads. An empty record is two zeros, and the file ends where it ends.

- **The runtime puts the counts on and takes them off**, between the
  statement and the file. A file sees bytes at an offset as for any other
  access, so every file serves records in sequence, a host's own among
  them.
- **Writing puts the items together in the statement's buffer**, which
  grows with them, the count before and after, and all of it goes to the
  file by one call when the statement ends. The record is then the last
  of the file, as with text: what the file held after it is cut off when
  the unit is next rewound, backspaced or closed, and a read before that
  finds the end.
- **Reading takes the count first**, and the unit is after the record
  from then on, whatever the items take. The record is fetched when the
  first item asks, once, and an item that is the whole record is read
  straight to where it goes. What the items leave is passed over, so a
  statement with no item skips a record, and an item past the record's
  end fails the statement with the next record still next.
- **`BACKSPACE` steps back by the count after the record**, which is what
  that count is for. Read forwards it is passed over unread, as the
  reference compiler passes it.
- **A file that is not laid out so is refused** with the reference
  compiler's numbers: 5009 where the file ends inside a count, 5017 where
  it ends inside a record.

The bytes written and the status of each statement are checked against
the reference compiler's for the same program, a file of its writing
among the tests. [`VARIANCES.md`](../../VARIANCES.md) has the two places it is
not followed.

`SequentialRecordTrials` sets a record of 64 bytes in sequence
against the same record by number, each two items, in a file in memory,
three runs:

| A run of 64 records | In sequence, over by number | By number again, over by number |
|---|---|---|
| read | 1.30, 1.29, 1.36 | 1.00, 1.00, 1.00 |
| written | 0.85, 0.88, 0.88 | |

A read in sequence calls the file twice, for the count and for the
record, where one by number calls it once, and that is the third it is
slower by, some 45 ns. A write is faster, since a record by number is
cleared to its length first. A record by number goes through the same
calls for its items as before, changed in two places: where a record ends
is read from the statement and no longer from the unit, and what a writer
does for an item that does not fit is a method apart. What that did to it was
not measured, the benchmark tool having no way to set one build against
another.

## A statement notes its unit and its record beside its program unit

`FortranIOContext.CurrentUnit` and `CurrentRecord` say them, for a file that
wants to know which record of which unit a read is for; the runtime reads
neither. That is two more stores for every statement that names a unit or a
file. `ProgramUnitTrials` does the two once more beside a read of a
record of 1024 bytes from a file in memory, and three runs gave 1.01, 1.01
and 1.02, each within what the pairs of one run differ by.

## A format is followed as the items come

A format is a character value, most often a constant and sometimes put
together when the program runs. One given as text the runtime reads then,
and keeps the last few as read, eight unless a context is told another
number, since a statement is mostly run again with the format it had and a
procedure has a handful that it uses in turn. A format is found among those
kept by what it says, and one more than are kept puts out the one kept
longest. A statement may give its format read already instead, a
`FortranFormatSpecification`, which is looked for nowhere; translated code
does for a format written in its source: `emitted-code.md`, *A format
written in the source is read once for its library*. Where a
statement is in its format is held in a list the context lends it, the
places as values in the list, so that a formatted statement whose format
is kept takes no memory of its own; a test holds the runtime to that.
A formatted `READ` or `WRITE` is a call that begins it with the unit and the
format, a call for each item, and one that ends it. Each item's call follows
the format to the next part that takes a value, doing on the way what the
parts before it ask, blanks, text, the end of a record, and edits the item
as that part says; when the format is used up and items are left it starts
again as the language lays down, on a new record. The item's call is typed
as the item is, an integer, a real, a logical or a character value, which is
how the runtime can refuse an integer under `F` editing as the reference
compiler does. What the runtime writes for each kind of editing was set
against the reference compiler's output line by line, and the tests keep
that output.

## A statement that does not advance leaves its record open

`WRITE ( unit, format, ADVANCE = 'NO' )`, of Fortran 90, writes what its
items come to and does not end the record; the next statement on the
unit goes on in it.

- **What the statement wrote goes to the file as the statement ends**,
  without the end of a line, as the `$` edit descriptor of older
  compilers has done here from the start. The statement after begins at
  that place, so a position in its format, `T` or `X`, is counted from
  where it began, as the language has it.
- **Where the format stops past what was written, the blanks are
  written**: after `'(I4,4X)'` the next statement begins four places on.
  The `$` descriptor writes none, as the reference compiler's does not.
- **The unit remembers that its record is open.** What leaves the place
  in the file ends the record first: `CLOSE`, `REWIND`, `BACKSPACE`,
  `ENDFILE` and the end of the program. What takes bytes in the order
  they come, the screen, is left as it is, as the reference compiler
  leaves it.
- **A record the format ends inside the statement is ended**, by a slash
  or by the format starting again; only the last stays open.
- **The word is read as the program runs**: `YES` or `NO`, in either
  case, with blanks after it or none. Any other is the statement's
  failure, with the status of a value the language does not know, and
  nothing is written.
- **Refused when translating**, as the language has it: `ADVANCE` in a
  list-directed statement, with a record number, or on a character
  variable.
- **Not taken yet**: a `READ` that does not advance, with `SIZE=` and
  `EOR=`.

## A number is rounded from its exact value, half way to even

The digits come from the framework's own conversion, which is exact to any
length, and are then laid out as the format asks. The framework rounds a
number that is exactly half way upwards, and the reference compiler's
library to the even digit, so that case is settled here: where twenty digits
past the last one kept still look like a half, the number's whole expansion
is taken and looked at. It is rare, and only it pays for the long
conversion.

## `G` editing follows the rule of the language for the number's exact value

A number is written without an exponent where it lies between a tenth and
ten to the count of digits, each less half a unit of the last digit written,
and with one otherwise.

- **The number is rounded to its digits first, and where the point then
  falls says the form.** That is the rule, in the words later standards
  give it, and it needs no limit worked out: the digits come from the
  number's exact value. A number within a bit of a limit so falls on
  the side its value puts it.
- **The reference compiler differs there, and is not followed.** Its
  library works the limits out in floating point, and a number within
  a bit of one may fall on the other side: the number of double
  precision nearest 0.999995 is below it and rounds to `0.99999` in
  five digits, and that library writes `1.0000`. The runtime did the
  same steps for a time and wrote the same; it was measured, and the
  rule taken. `VARIANCES.md` has the row and what was measured.
- **The number is then written as `F` writes it**, in the field less the
  blanks that stand for the exponent, four or the exponent's digits and
  two. A number that fills that narrower field fills the whole with
  asterisks. The scale factor counts only where an exponent is written.
- **A value that is no number is written and read as its own letter has
  it**: an integer as `I`, a logical value as `L`, characters as `A`.
  The digits after the point may then be left out.
- **`B`, `O` and `Z` of Fortran 90 write the bits of a number** in
  binary, octal and hexadecimal digits: a whole number of either size
  as its bits in two's complement, and a real as the bits it is stored
  in, as the reference compiler takes one. As many digits as the number
  has, no fewer than the descriptor asks for, at the right end of the
  field; a width of nothing is as wide as the digits; nothing is one
  digit, or blanks where no digit is asked for at least; asterisks
  where the digits do not fit; and a field with fewer places than the
  digits it is to have at least is a fault of the format. They read a
  whole number the same way, blanks passed over or zeros as `BN` and
  `BZ` say, and refuse a digit the base has not and a number with more
  bits than the variable.
- **A number is laid out in bytes of the stack, and no string is made
  of it.** A field is written from there into the record: a whole
  number, a real under every descriptor and by a list, a logical value
  and the bits of a number. A field wider than any program writes, more
  than 512 places, takes its bytes from the heap.
- **The digits of a real are those of its shortest form wherever they
  say the same as its exact value rounded.** The shortest form is the
  fewest digits that say the number apart from every other of its
  precision, which the platform gives quickly; the exact expansion to
  twenty digits past the last one kept, which is what decides a
  rounding, costs several times as much. They say the same:
  - where the shortest form has more digits than are kept, and what
    follows the last kept is not a five and nothing more. No number
    half way between two rounded ones can lie between the shortest
    form and the exact value, since it would say the value apart in
    fewer digits and be the shortest form itself;
  - where it has no more digits than are kept and no more than fifteen
    are: padded with zeros it is the nearest number of so many digits,
    those lying further apart than the numbers of the precision;
  - where it has seventeen digits and seventeen are kept, as a list
    writes a number of double precision.

  Anything else is rounded from the exact expansion as before: a five
  and nothing more after the last digit kept, which may be half way or a
  hair to either side; sixteen digits or more of a number whose shortest
  form has fewer; and the smallest numbers, which have lost bits of
  their precision, so that the reasoning does not hold for them.
- **Measured**, `NumberTextTrials`, a line of four numbers against a
  line of text as long, before and after: under `F12.4` 77 times a line
  of text and then 17, under `E12.4` 85 and 17, under `G12.5` 163 and
  30, by a list 49 and 20, and whole numbers under `I12` 6 and 4. A line
  of numbers allocates what a line of text does, and nothing for its
  numbers.
- **Held to the code it replaced**: 57 million fields of numbers and
  descriptors drawn at random, among them numbers of any bits, exact
  halves, numbers a hair from a power of ten and the smallest there
  are, came out the same from both, to the character. That was run
  once, on the machine this was written on; what stays in the tests is
  every case of a field's characters the reference compiler wrote.
- **`L` of no width is one column wide**, written and read. No
  standard has it, programs do, and the reference compiler takes it so;
  another compiler takes it as two columns, and the reference's reading
  is the one followed.
- **`G` of no width, of Fortran 2008, is as wide as what is written**,
  whatever its type: a whole number as `I0`, a logical value as one
  letter, text as it is, and a real as `G` writes it with no blank
  either side. With no digits given, a real has as many as tell it from
  any other of its precision, seventeen or nine, and an exponent of
  three digits or two, as the reference compiler writes them.
- **A group repeated without limit, `*(...)` of Fortran 2008**, is used
  as often as the list has items for it, and the format ends where the
  list does. One that takes no item would never end, and is no format.
- **`ES` of Fortran 90** is `E` with one digit before the point whatever
  the scale factor, and is taken as the other small forms of that
  language are.
- **`EN` of Fortran 90** writes an exponent that is a multiple of three,
  with one to three digits before the point, the number rounded to
  those and its decimals from its exact value. Where the rounding
  carries, the number is a one and zeros with a digit more before the
  point, or with one digit and the next exponent. The reference
  compiler settles how many digits to work out before it rounds, from
  an estimate, and for a number within a bit of a power of ten writes
  a digit less or cuts the last one off; that is not followed either,
  and `VARIANCES.md` has the row.
- **A scale factor with `F`** moves the point of the number written, and
  is given to the rounding as so many more digits to keep, so that no
  digit is worked out from a product.
- **`SP` has a number that is not negative written with a plus sign**,
  an integer or a number of any other editing, from there to the end of
  the statement or to an `S` or `SS`, which take it back.
- **`T`, `TL` and `TR` say the column the next item begins at**, counted
  from the first, or back or on from where the record has come to. A
  record written is as long as the furthest column written, whatever
  was written after it further left, and columns passed over are
  blanks; `TL` does not go back past the first column.

## A field read as a number is read as the reference compiler's library reads it

The language says what a field of digits, a point and an exponent is, and
leaves the rest, which programs meet all the same: a field with a sign and
nothing else, a blank inside an exponent. So the reader is written to that
library's answers, which the cases below gave, 1,134 of them:

- **A blank counts for nothing, or for a zero**: `BLANK` in `OPEN` says
  which for the unit, nothing by default, and `BN` and `BZ` in a format
  say it from there to the end of the statement. Blanks before the
  field's first character never count, and a field of blanks is zero.
  As zeros they count in the exponent too, so that a short number at
  the left of a wide field is a large one.
- **A sign with nothing after it is zero.** In a field read as an
  integer it is no number, unless blanks are zeros.
- **An exponent follows `E`, `D` or `Q`, in either case, or a sign
  alone.** Blanks straight after the letter never count, and it has to
  have a digit.
- **No exponent beyond 9999 either way**, counted once the point is
  where the format puts it for a field that has none: such a field is
  no number, where a smaller exponent that the type cannot hold gives
  an infinity or a zero.

## A unit no `OPEN` connected is opened by the statement that uses it, where the context names the file

The language leaves it to a compiler which units a program may use unopened,
and compilers since the first on Unix connect any unit, to a file `fort.`
and the unit's number in the working directory. A library does not: it would
leave files wherever its host happens to run. So a context has an option,
`ImplicitOpenFileNameTemplate`, nothing by default, and the statement fails
as it did.

- **Given the template, the statement opens the unit as an `OPEN` that
  names the file would**, and goes on: for formatted transfer where the
  statement has a format, and for unformatted where it has none, in
  sequence either way. `ENDFILE` opens for unformatted transfer, which
  is what the reference compiler was seen to do; `REWIND` opens nothing
  and `BACKSPACE` fails, as there. Access by record number is never
  implied, having a record length to say.
- **The template is the file's name with `{unit}` for the number**:
  `fort.{unit}` is the name compilers use, and `{unit:000}` writes the
  number by a format of the platform's. `{env:NAME}` is an environment
  variable. Named placeholders, since the template is written in a
  settings file by whoever runs the program; a numbered one would be
  the platform's own notation and say nothing there.
- **It is taken apart once, when the context is made**: the variables
  are read then and never again, a placeholder that is not known or a
  variable that is not set is refused then, and a name is afterwards
  the pieces with the number between them. A template without `{unit}`
  is refused, since it would give every unit one file.
- **What the name stands for is the `FortranIO`'s to say, as for any
  file.** The request says that no `OPEN` asked for it, `IsImplicit`,
  and a rule may take files by that: to memory, to a folder, or to no
  provider, which refuses them.
- **A program run on its own has `fort.{unit}`**, with the console and
  the command line it has for the same reason: it is then the program
  the reference compiler would have built.

## A format given by a variable is one of the formats its unit assigns the variable

`ASSIGN 10 TO F` gives the variable the label's number, as it does for an
assigned `GO TO`, and `WRITE ( 6, F )` tests the variable against each label
of a `FORMAT` statement that an `ASSIGN` of the method gives it, and passes
that statement's text. The texts are constants of the method, so nothing is
looked up when the program runs but the number.

## A character array named as a format is its elements end to end

The language has it so, and programs that build a format in pieces rely on
it; an element of one is that element alone.

## `ENDFILE` makes the record before the unit's position the last

The file is cut there, as a `WRITE` in sequence cuts it, and the unit is
left after its end: a `READ` finds the end of the file, and `BACKSPACE`
steps back over that end before it steps over a record.

**`INQUIRE` answers of a connection what `OPEN` made it**: `ACCESS`,
`SEQUENTIAL`, `DIRECT`, `FORM`, `FORMATTED`, `UNFORMATTED`, `BLANK`,
`RECL` and `NEXTREC`, by unit and by file. Where nothing is connected
the words are the reference compiler's, `UNDEFINED` and `UNKNOWN`, and
so is the record length of a unit read in sequence, the largest
integer, which says that it has no limit.

## Formats are set against the reference compiler by cases that are made

A list of formats and a list of values give a program that writes each value
with each format; what the reference compiler's build of it wrote is kept in
a file beside the runtime's tests, one case a line, and a test writes every
case again and compares the fields character for character. A value is kept
as its bits, so that the test is given the number the program had and not
one read back from decimal. The limits of `G` have a file of their own: each
limit and the numbers one bit to either side of it, in both precisions. The
cases where that compiler departs from the rule are in a file apart, with
the field the rule gives and the field it wrote, and the test for them holds
the runtime to the first and away from the second. Cases that read have a
field where the others have a value, and the number the reference compiler
read from it.

## Text in sequence is lines, and bytes

A unit opened for formatted sequential access reads and writes records that
are lines. Reading finds the end of a line in the bytes itself, in a part of
the file read ahead for the unit, and takes a line feed, a carriage return,
or the two together for it, so a file made on one system is read on any
other. Writing ends a record with the running platform's line ending, which
is what the reference compiler writes there, or with whatever `NewLine` is
set to. A record written becomes the last of its file, as the language has
it: what followed it is cut off when the unit is next rewound or closed.
Nothing is decoded or encoded on the way, so text that is not ASCII passes
through as the bytes it is.

## An unformatted file of the other byte order is read and written

A file is in the order of the machine that runs the program unless something
says otherwise, as in FORTRAN, where the standard says nothing of it and
each compiler has an extension. Four places can say it, and the first that
says one decides:

1. *The file a provider gives*, `FortranFile.ByteOrder`, set when the
   file is made. A rule of the `FortranIO` may say one, `ByteOrder`,
   which the disk's provider gives every file the rule takes, so which
   files are of an order is a matter of the rules: the name, the program
   unit, anything the request holds. The request has what the statement
   asked for, to be seen and not obeyed.
2. *`CONVERT=` on the `OPEN`*, `NATIVE`, `SWAP`, `LITTLE_ENDIAN` or
   `BIG_ENDIAN`, which the translator passes as one more argument given
   by name. It is outside FORTRAN 77, and is taken because the reference
   compiler and Intel's give it one meaning; `SWAP` is the reference
   compiler's alone.
3. *The context*, `FortranIOContext.ByteOrder`, from
   `FortranContextOptions.ByteOrder`.
4. *The `FortranIO` the name was resolved by*, `ByteOrder`, which it
   has from `FortranIOOptions.ByteOrder`: the shared one for every
   context given it, or the context's own, `Local`, where that took the
   file. The connection says it, a context not knowing which of the two
   answered.

- **The order is the reference compiler's own:** what is said from
  outside the program before the statement, and the statement before a
  default, so that a host can put a program right without translating it
  again. The reference compiler's environment variable is not read: a
  context's variables are for what the program asks for, and the
  options say it with a type.
- **It ends as one flag of the unit**, set when the file is opened and
  kept: whether the file's order is the other than the machine's. A
  `CONVERT=` on a unit that is connected already says nothing, as with
  the reference compiler.
- **Every number of an unformatted transfer is turned round** on the
  way, in sequence or by record number, by the size the item's call
  gives, and so are the counts around a record in sequence. Text is
  left as it is, and a formatted file has no order to turn.
- **A file of the other order read as the machine's** has counts that
  mean nothing, as often as not a huge one. A record of a megabyte or
  more by its count is set against the file's length before a buffer is
  made for it, so such a file fails its first read and takes no memory.

The bytes written are the reference compiler's for the same statements,
and a file of its writing is among the tests; Intel's compiler was seen
to write the same but for a `LOGICAL` that is true, which it writes as
-1 in either order.

`ByteOrderTrials` sets records in sequence of the other order
against the same in the machine's, each an integer and an array of seven
double precision values, in a file in memory, three runs:

| A run of 64 records | The other order, over the machine's | The machine's again, over the machine's |
|---|---|---|
| read | 1.39, 1.38, 1.36 | 1.00, 1.00, 1.00 |
| written | 1.62, 1.62, 1.59 | |

That is 35 to 70 ns a record for its two items and two counts. A unit in
the machine's order pays one test for an item, of a value the statement
holds; what that did to it was not measured, the benchmark tool having no
way to set one build against another.

## Text by record number is records of one length, with no line endings

A unit opened for direct access and formatted holds records of the length
`OPEN` gives, in characters, and a statement names its record by `REC` and
has a format. It is laid out as the reference compiler lays it out, and is
the nearest thing in the runtime to an internal file: the same format, items
and buffer, and a record of a fixed length at the end of them.

- **Writing fills the record with blanks** after what the items wrote,
  and writes it whole, with nothing to end it. One longer than the
  unit's fails the statement with the end of the record, -2, and is not
  written.
- **Reading takes a field past the record's end as blanks**, as text in
  sequence does, and a last record that the file ends in the middle of
  as followed by blanks.
- **A slash in the format moves to the record after**, read or written.
- **A record never written is zeros**, where a file has records after
  it, since that is what a file holds where nothing was written.
- **A record that is not there** fails a read with 5002, by number or
  reached by a slash.
- **The language has no list-directed transfer by record**, and no
  record number for a character variable; the translator refuses both.

The bytes written and the status of each statement are checked against
the reference compiler's for the same program.
[`VARIANCES.md`](../../VARIANCES.md) has the four places it is not followed.

`DirectTextTrials` sets a record of 40 characters by number against
the same text as a line in sequence, a format of one item, in a file in
memory, three runs:

| A run of 64 records | By number, over in sequence | In sequence again, over in sequence |
|---|---|---|
| written | 0.88, 0.88, 0.88 | 1.01, 1.01, 1.00 |
| read | 0.99, 0.98, 0.99 | |

A record by number has no line ending to add or to look for. Text in
sequence passes one more test for a record than it did, whether its unit
is one for direct access; what that did to it was not measured, the
benchmark tool having no way to set one build against another.

## A character variable read or written as text is an internal file

The statement gives the variable's address, the length of a record, and the
number of records: one for a variable, an element or a substring, and one
for each element of a whole array. Everything else is formatted or
list-directed transfer as it is for a file, so a format behaves the same
whatever its records are written to. A record is written to the variable
when it is whole, blanks after what was written, and one that does not fit
is not written at all.

## The screen and the keyboard are units 6, 0 and 5 until a file is opened on them, and are asked for as any file is

An asterisk for the unit is 6 to write and 5 to read. What each is, is asked
when the unit is first used, in the two places a file name is asked in:

- **The context's own first**: the writers and the reader a host set on
  it, `Output`, `Error` and `Input`. `UseConsole` sets the three to the
  process's console.
- **Then the console's provider of the shared `FortranIO`**: the one
  its options name, `ConsoleProvider`, or the one named
  `ConsoleFileProvider` where they name none. It is given a request that
  has no name and says which of the three it is for.
  `ConsoleFileProvider` takes those requests and gives the process's
  console; the providers for files take none of them, and no rule takes
  those units.
- **Where nothing gives one**, what is written is dropped and a read
  finds the end of the file, `FortranFile.NullConsole`: a console that
  is not there, which takes bytes in order alone as a console does, so
  that a program does on it what it would do on one. That is what a context
  gets without asking: it is one of perhaps many in a process, on as
  many threads, and the console belongs to the process and not to any of
  them.

A provider is asked once for each, and its file kept until the context
is disposed, or a `CLOSE` or an `OPEN` on the unit ends its being the
screen. A host that sets the context's own writer afterwards has it take
over, and gives the unit back to the providers by unsetting it. So a host
can send one context's screen to a log by a provider with a condition,
wrap it, or see which program unit wrote to it first; which unit writes
each line a file asks the context, `CurrentProgramUnit`.

## The screen and the keyboard are files that cannot seek

A `FortranFile` says so with `CanSeek`, and the same holds for any file a
provider gives that takes bytes only in the order they come, a pipe say:

- **It is for text in sequence.** An `OPEN` for direct access is refused,
  a `REWIND` leaves it as it is, and a `BACKSPACE` is refused.
- **It is never cut off.** A file that can seek ends after the last
  record written, which the runtime sees to; this one is never asked.
- **A read gives what has come**, and nothing only at the end, where a
  file that can seek gives fewer bytes than asked only at its end.
- **Nothing is read ahead of the line a statement wants.** The runtime
  asks the file again only when it holds no whole line, and a keyboard's
  file gives a line at a read, so a prompt written after a `READ` cannot
  come late. A carriage return at the end of what has come ends its
  line there; the line feed that may follow is not waited for, which at
  a keyboard would be the next line, and is skipped when it comes.
- **A keyboard that has ended may be asked again**, and is, where a file
  read again after its end is an error.

`TextWriterFile` and `TextReaderFile` are such files over a writer and a
reader of text, and are what the context's own three and the console's
provider are made of. Here alone bytes become characters, since a writer
takes characters and has an encoding of its own:

- **A character whose bytes come in two calls is written when the second
  has come**, by a decoder that keeps what a call left unfinished.
- **The program's bytes are taken for UTF-8**, of which ASCII is a part,
  unless the file is told another encoding: a program written for
  Latin-1 otherwise shows a mark for every byte past 127.
  `ConsoleFileProvider.Encoding` says it for the console.
- **A line of ASCII is widened and not decoded.** `ConsoleLineTrials`
  sets a line of 40 characters written to the screen, a writer that
  counts and keeps nothing behind it, against the same line written to a
  file in memory, three runs each:

  | The screen is reached | Ratio to the file |
  |---|---|
  | as before it was a file: a string made of the line, and written | 1.38 to 1.40 |
  | as a file, every line through the decoder | 1.55 to 1.58 |
  | as a file, a line of ASCII widened | 1.23 |

  The first allocates a string for every line and the other two nothing.
  A line with a byte past 127 in it, and every line in an encoding that
  is neither UTF-8, ASCII nor Latin-1, goes through the decoder.

One thing is as it was and differs from the reference compiler: after a
`CLOSE` of unit 6, a `WRITE` to it fails as to a unit that is not
connected, where the reference compiler opens a file named for the unit.
A context that names such files, `ImplicitOpenFileNameTemplate`, opens
that file as the reference compiler does.

## List-directed output is laid out as the reference compiler lays it out

The language leaves the layout to the compiler, and a program written
against one compiler reads what that compiler writes, so the runtime writes
the same: a blank to begin the record, an integer in eleven columns, a
number to all the digits its type holds, plain where it is neither very
large nor very small and with an exponent otherwise, a character value as it
is, and a blank between two items unless both are character values. The
record is one line however long. Reading takes values apart at blanks,
commas and the ends of records, with what the language allows there: a value
in apostrophes or quotation marks, which may run on into the next record, a
count and an asterisk before a value given several times, two commas for an
item that keeps its value, and a slash that ends the list. The item's own
type says how its value is read, as with a format, and the item's call is
the same call.

[*A call from outside runs in a call scope, which a context enters for a procedure in one way*]: runtime.md#a-call-from-outside-runs-in-a-call-scope-which-a-context-enters-for-a-procedure-in-one-way
