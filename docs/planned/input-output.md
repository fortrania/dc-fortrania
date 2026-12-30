# Input and output: what is left

The input and output still to build, what is left of what was decided,
and what a statement still allocates. One of the parts of what is
planned, which [`PLANNED.md`](../../PLANNED.md) lists; what is built of the
same is in [`docs/design`](../design).

## Input and output still to build

The design has what exists. Left:

- A unit given otherwise than by an integer, and an `INQUIRE` that names
  both a file and a unit.
- **A `READ` that does not advance**, of Fortran 90, with `SIZE=` and
  `EOR=`: refused when translating, `READ with ADVANCE`.
- **`NAMELIST`**, of Fortran 90: the translator knows no such
  statement, and refuses a transfer that names a group, `READ with NML`.
- **The specifiers of `OPEN` of Fortran 90**, `POSITION=`, `ACTION=`,
  `DELIM=` and `PAD=`, and `NEWUNIT=` of Fortran 2008: refused when
  translating, `OPEN with POSITION` and its like.
- **`INQUIRE` of how long a record of a list is**, `IOLENGTH=`, of
  Fortran 90: not translated.
- **Stream access**, `ACCESS='STREAM'` of Fortran 2003: it translates,
  and the `OPEN` fails as the program runs, with the status of a value
  the language does not know.
- In formats, the descriptors of later Fortran that are not read yet,
  each a format error as the program runs: `DC` and `DP` for a decimal
  comma, and `RU`, `RD`, `RZ`, `RN`, `RC` and `RP` for the rounding, of
  Fortran 2003, with `DECIMAL=`, `ROUND=`, `SIGN=` and `BLANK=` of the
  statements; `DT`, which waits on derived types; `EX` and an exponent
  as wide as it needs, `E0`, of Fortran 2018; `AT` and `LZ`, `LZS` and
  `LZP` of Fortran 2023, with `LEADING_ZERO=`. Of compilers' own: `Q`,
  and a width given by an expression in angle brackets. A real is not
  read by `B`, `O` or `Z` yet. The descriptors for the rounding and the
  comma change how every number is converted: the rounding of a number
  from its shortest form, which the design has, holds for rounding to
  the nearest alone, so each other way of rounding takes the exact
  expansion until it has reasoning of its own.
- **The reference compiler's `G` and `EN` as a setting.** What that
  compiler writes for a number within a bit of a limit was built and
  then taken out: the limits of `G` worked out in the number's own
  precision, and for `EN` the count of digits settled from an estimate
  before the number is rounded. Both are in the history of the
  repository, in the changes that brought `G` and `EN`. To come back as
  a setting with the others for variances, for a host that is held to
  that compiler bit for bit.
- **A comma that ends a field read as a number before its width is
  used up**, which the reference compiler takes: the number is what
  stands before the comma, and the next field begins after it. Here the
  read fails, with the status 5010. Measured: `12,345` read by `(I5,I5)`
  is 12 and 345 to the reference compiler's build.
- **A second `ENDFILE` on a unit that is after its end** does nothing
  here, and is refused by the reference compiler's build with the status
  5001. A `WRITE` after one `ENDFILE` writes on from the end in both,
  measured.
- **More of the formats checked by cases that are made**: lists for the
  letters built before there were any, `I`, `F`, `E`, `D`, `L` and `A`,
  fields too narrow and formats that are wrong among them, and each new
  edit descriptor with its lists. The tool that makes them, and a third
  compiler beside the two: *Conformance against a reference compiler:
  what is left*.

**The screen and keyboard are files**, built, [*The screen and
the keyboard are units 6, 0 and 5 until a file is opened on them, and are
asked for as any file is*][]. Left of it:

- **The first column of a line written to a printer** was once an
  instruction to it, a blank for a new line, `1` for a new page. The
  reference compiler writes the character as it is, and so does this
  runtime; a file put around the screen's could carry it out for a host
  that wants it.

A further way wanted is to turn what the toolkit writes to its error
output into an exception, which interrupts where the original only
informed, and so depends on how the code being run uses that output.

A program translated to run on its own has the console, as the FORTRAN
did; a library leaves the screen and keyboard unset, and the managed
layer decides what it shows of what the program writes there, its error
messages above all. One thing more is decided and not built:

- A program's contexts are to be configurable from the host's settings, the
  usual application settings among them. `FortranContextOptions` is what
  they are read into, and the services a context is made with are given
  beside it, to its constructor, where a container of the host's can
  hold them: `docs/design/runtime.md`, [*A constructor of theirs leaves
  nothing to a default*][]. Several named contexts are wanted, each its
  own program. It is the hosting package's.

**A file read from memory, as a snapshot or mapped**, is built:
[*A file on disk may be held in memory while it is read, as
a snapshot or mapped*][],
with the contract of a region of memory taken for a file,
`MemoryRegionFile`. Left of it:

- **A snapshot taken without the system's file cache**, unbuffered
  where the system allows it, so that a large file is not held twice
  while it is read. It needs the block and each read cut to the disk's sector, and a
  flag the platform's own file calls do not offer by name; to be
  measured on a file of a gigabyte or more before it is built.
- **What opening costs**, a whole read against nothing, and what a
  mapping costs for the first touch of each page, are to be measured on a
  large file, with the reference sources' own files when their
  repository takes the package.
- **A store handing out its bytes in place of a copy.** A program still
  copies each record it reads into its own variables, and a record taken
  apart into several items is copied twice, into the context's buffer and
  out of it. A file whose bytes are in memory could hand the context a
  span over them and save the first copy; it is an ability a file may or
  may not have, to be measured before it is built.

**What a write does to a file on disk is a setting of its own**, and is
built, all three answers of it for every way of holding a file:
[*What a program may do to a file on disk is a setting of
its own*][] and [*Under `CopyOnWrite` a program reads and writes, and
nothing it does reaches the disk*][]. Left of it:

- **A file read from the disk and written once is copied whole** under
  `CopyOnWrite` where the provider holds nothing in memory: a snapshot
  is taken at the first write. A host that would have a page copied in
  place of the file says `Mapped`.
- **Nothing lets go of what a `FortranIO` keeps and no unit has opened
  for a time.** A host lets go of it itself: `docs/design/files.md`,
  [*A `FortranIO` knows every file a unit has open through it, and a
  host sees them as its `FileEntries`*][].
- **A context does not show its own files.** Each keeps a list of its
  units for the `FortranIO`'s `FileEntries`, so a view of one context's,
  which files it has open and under which unit numbers, costs little:
  as `context.IO.FileEntries`, the same entries for this context alone,
  or as each entry of the `FortranIO`'s saying which contexts have the
  file. It is for a host that wants to know what a program had open,
  when it failed say.
- **What a name stands for is worked out again at every `OPEN`**: the
  path made full, its case folded where the file system has none, and
  hashed to find the file's count. An operating system keeps such
  answers, a cache of names beside the files they stand for, and a
  context could keep the last few of its own, so that a program that
  opens one file again and again pays once. A context keeps the last
  name it made full already, and its folder never changes, so what a
  name stands for there does not either. What more would cost is to
  be measured before it is built. What .NET's
  concurrent dictionary does already is what such a cache is built on
  in a kernel: a lookup takes no lock, and what it may still be reading
  is not given back under it, the collector seeing to that.
- **A rule is found by asking each in turn**, at every `OPEN`. A
  provider of many rules for single files would want them found by
  name.
- **What lies behind a file is in memory until the last unit is
  closed**, though it is on the disk from the first flush. A program
  that appends for a long time holds all it appended. A mapped file is
  to be mapped again at its new length when it is flushed, and what was
  behind it let go; that changes the memory a write goes to while other
  units write, which is why it was left.
- **A snapshot written back is written in megabytes that were written
  to**, and what lies behind it whole at every flush.
- **What writing a file back costs**, and what a file costs to read once
  part of it lies behind, were not measured.

**A file written in memory may be of any length**, and is built:
[*A file kept in memory is blocks of the heap, and is never
moved*][]. Nothing of two gigabytes or more was written in a test, on a
machine that may not have them.

## A file on a disk is to be known by what the system knows it by

The disk's provider knows a file by its full name, [*What a provider knows
a file by is a `FortranFileIdentity`, asked once for a statement*][], so a
file reached by a link, or by two links to one file, is two files: an
`INQUIRE` of one does not find the other open, who else may have the file
is counted for each alone, and each has a buffer and a copy in memory of
its own. Of two compilers asked with a hard link, the reference compiler
takes the two for one file and Intel's for two, `VARIANCES.md`. Decided,
and not built:

- **The operating system is asked which file an open file is**: the
  volume and the file's number there, which every name of the file leads
  to. The platform has no call for it, so it is a call of each system's
  own library, kept in one place in the runtime with what each system
  fills in, behind one reader that says what a file is or that the
  system does not say.
- **Only where the answer can be relied on, by a few rules a system.**
  On Windows, where the system gives the file's long number, and of a
  file on another machine only by a recent version of the protocol; on
  macOS and FreeBSD, where the system says the file system is the
  machine's own and it is not of the kind that has no links and makes
  its numbers up; on Linux, where the file system is one of a short
  list of those kept on a disk or in memory. Anywhere else, where the
  call fails, and where the answer is all zeros, the file is known by
  its full name as it is today. What kind a file system is is asked once
  for each volume and kept.
- **The file is opened first, and the open file is asked.** A statement's
  connection opens the file when it first needs to know which file it
  is, and keeps it for the `OPEN` that follows; an `OPEN` that replaces a
  file empties it only once nobody else is found to hold it. An `INQUIRE`
  of a name opens nothing and asks by the name.
- **What the system says comes first, and the name after.** A file is
  looked for by what the system knows it by; where it is not found so, a
  file known only by that name is the same file, which one held in memory
  and not yet on the disk is.
- **`UseSystemFileIdentity` turns it off**, in the options and for the
  files of a rule. Whether it is on unless set is decided when the
  whole is measured on the families of a library.

**What asking costs**, measured on hosted machines, each figure the
middle of 15 rounds of 400 in one process, as a share of opening a file
and closing it there:

| System | An open file asked | A name asked |
|---|---|---|
| Linux, x64 and Arm64 | 0.13 to 0.24 | 0.24 to 0.30 |
| macOS, Arm64 and x64 | 0.03 to 0.06 | 0.09 to 0.18 |
| Windows, x64 and Arm64 | 0.07 to 0.18 | 0.65 to 1.24 |

Windows has no way to ask of a name that does not open the file, which is
why the file is opened first: asked by name, every `OPEN` there would cost
nearly two. What kind a file system is costs about what asking an open
file does on a machine's own disk, and 12 to 33 times an opening on some
others, which is why it is kept for each volume.

## Input and output as a whole: what is left of what was decided

Decided and built: the design, from *An input or output statement is
calls on the program's `FortranIOContext`* on, has the calls a
translation makes, the two names for each thing, what is shared and
what is a context's, and what a host's code sees of a statement. Left:

- **A record of two gigabytes or more** is written by the reference
  compiler in pieces, a negative count marking one that goes on or one
  that went before. The runtime refuses to write one and to read one,
  until a record that size is wanted.
- **A long record is held whole in memory** until its statement ends,
  and a machine may not have that much to give. It is to go through a
  buffer of a fixed size: written, what the buffer holds goes to the
  file each time it fills, and the count before the record is put right
  when the statement ends, which every such file allows, since none is
  opened that cannot seek; read, the buffer holds the part of the
  record the items are at. What it costs is that a statement that fails
  has then written part of its record. It comes with records in pieces,
  which need it, and the size from which a record is passed through is
  to be a setting.
- **The count and the record are two calls to the file** when a record
  is read. One call that takes the count and what is likely the record
  with it, by the length of the record before, would halve what a small
  record costs from a disk file with no buffer, some 6 to 8 µs a call.
  To be measured when a program with such files is at hand.
- **No other width of a record's count is offered.**
- **`CONVERT=` in `INQUIRE`**, which the reference compiler answers.
- **What a unit in the machine's byte order pays for the test of it** is
  to be measured when the benchmark tool can set one build against
  another.
- **The screen and keyboard are to follow the rule for a context's own
  files**: the context's own `FortranIO` first, then the shared
  providers.

**An extension of a compiler is taken where two agree and nothing
changes.** `CONVERT=` is outside FORTRAN 77. One is taken where the
reference compiler and another compiler in wide use give it the same
meaning and it adds to a call without changing one, and then when a
program at hand needs it and not before.

**What later standards add fits what is there**, and none of it is
planned. An encoding named on `OPEN` is a conversion in the context,
between characters and the bytes of a line, and a member of the request.
A file reached as a stream of bytes is what a `FortranFile` is. A
`FLUSH` statement calls the `Flush` a file has. A unit number the
runtime chooses is negative, which the table of units does not take
yet. The larger work is the translator's: a second kind of character
changes how every character value is written.

## What a statement still allocates

A number is written with nothing allocated for it: the design has that.
What is left was found by reading the runtime for what it makes as a
program runs, and none of it is measured yet. Each is to be built with
the trial `docs/rules/performance.md` asks for, and where a trial shows
nothing to gain it is to be left.

- **A format is read as the program runs**, and found again by its
  text among the few a context keeps. To be tried: since nearly every
  format is a constant the translation knows, a format read once for
  the statement that has it and handed to the runtime as it is.
- **An `OPEN`, a `CLOSE` and an `INQUIRE` make a string of each name
  and each word they are given**, `STATUS='OLD'` among them. That is
  nothing to a program that opens a file once, and something to one
  that opens a file for every piece of its work; `OpenCloseTrials` is
  where it would show. The words are few and known, and can be told
  from their bytes.
- **A number exactly half way takes its whole expansion**, 770 digits in
  an array of its own: 0.125 under `F6.2`. The digits a number of
  double precision has are known from its exponent, and are few for the
  numbers that are half way, which are short in binary: the expansion
  could be asked for no further than that, in bytes of the stack.
- **What a failure makes is left as it is**: its message is a string,
  and a statement that fails is not one to make fast.

Looked at and found to allocate nothing as a program runs: the buffers
of a record, of an internal file and of a list's value, each taken once
and used again; a real and a whole number read from a field; and text
written and read.

[*A file kept in memory is blocks of the heap, and is never moved*]: ../design/files-in-memory.md#a-file-kept-in-memory-is-blocks-of-the-heap-and-is-never-moved
[*A file on disk may be held in memory while it is read, as a snapshot or mapped*]: ../design/files-in-memory.md#a-file-on-disk-may-be-held-in-memory-while-it-is-read-as-a-snapshot-or-mapped
[*What a provider knows a file by is a `FortranFileIdentity`, asked once for a statement*]: ../design/files.md#what-a-provider-knows-a-file-by-is-a-fortranfileidentity-asked-once-for-a-statement
[*A constructor of theirs leaves nothing to a default*]: ../design/runtime.md#a-constructor-of-theirs-leaves-nothing-to-a-default
[*A `FortranIO` knows every file a unit has open through it, and a host sees them as its `FileEntries`*]: ../design/files.md#a-fortranio-knows-every-file-a-unit-has-open-through-it-and-a-host-sees-them-as-its-fileentries
[*The screen and the keyboard are units 6, 0 and 5 until a file is opened on them, and are asked for as any file is*]: ../design/input-output.md#the-screen-and-the-keyboard-are-units-6-0-and-5-until-a-file-is-opened-on-them-and-are-asked-for-as-any-file-is
[*Under `CopyOnWrite` a program reads and writes, and nothing it does reaches the disk*]: ../design/files-in-memory.md#under-copyonwrite-a-program-reads-and-writes-and-nothing-it-does-reaches-the-disk
[*What a program may do to a file on disk is a setting of its own*]: ../design/files-in-memory.md#what-a-program-may-do-to-a-file-on-disk-is-a-setting-of-its-own
