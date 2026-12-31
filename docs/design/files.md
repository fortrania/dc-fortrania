# Files and who provides them

How a file name reaches what holds the file: providers and rules,
connections, and who else may have a file.
One of the parts of the design, which [`DESIGN.md`](../../DESIGN.md) lists.

## A file name goes to the provider a rule names, and a stream can be given a name

What a name stands for is asked in two places, the context's own first.

- **A `FortranIO` of the context's own**, `FortranIOContext.Local`,
  where its host gave it one: what its rules take is its, and the rest
  is left to the next. It is how a host names a stream or bytes for one
  context alone, mounted in a provider of that `FortranIO`'s. A context
  once kept such names itself, `Register`, outside everything a
  `FortranIO` decides: no rule took such a file, and it was not held,
  counted, synchronized or listed. That is gone, since the one way does
  all of it.
- **The context's `FortranIO`**, whose rules say which of its providers
  gives the file and how it is treated. That provider answers everything
  about the file: whether it exists, under what name it is the same file
  as another, opening it and deleting it.

`FortranIO` is the shared half of a program's input and output, as
`FortranIOContext` is one context's. A host makes one and may give it to
several contexts, which then find the same files under the same names.
Every context is given one, to its constructor, and none makes its own.
How the two are made, and who disposes which and when, is in
`runtime.md`: [*A constructor of theirs leaves nothing to a default*][]
and [*What an object of the runtime is given it leaves, and what it
makes it disposes*][]. What it holds and how a request finds its way:

- **`DiskFileProvider` has the files of the disk:** a name is a path on
  disk, opened through the operating system's own handle and read and
  written a record at a time with no buffer in between; a file that may
  only be read is opened for reading.
- **`MemoryFileProvider` keeps every file in memory:** a program that
  writes files and reads them back finds each as it left it, and nothing
  reaches the disk. Contexts given one `FortranIO` that holds it share
  its files, and a context given a `FortranIO` of its own has files no
  other sees. A file there is blocks of the heap and may be of any
  length: `files-in-memory.md`, [*A file kept in memory is blocks of the
  heap, and is never moved*][]. A host mounts memory of its own there
  under a name, which a program reads and does not change:
  `files-in-memory.md`, [*A file a host mounts is the host's*][].
- **A provider has a name, and a rule names the provider it means.** The
  name is the provider's type's unless it says another, `Name`, and is
  one of a kind among a `FortranIO`'s providers. A provider is never asked
  whether a file is its own: what it is asked about, it answers.
- **One provider may be the default**, and takes every file no rule
  gives to another: the one `DefaultProvider` names. Where it names
  none there is none, and every rule names its provider; which provider
  was given first says nothing, so the providers are in no order. A
  `FortranIO` given no providers has none, and makes none for itself.
- **One gives the units a program starts with**, the screen and the
  keyboard, and no rule takes those units: `input-output.md`, [*The
  screen and the keyboard are units 6, 0 and 5 until a file is opened on
  them, and are asked for as any file is*][].
- **A file is routed once.** A unit keeps the provider that opened its
  file and how the file was treated, and a `CLOSE` that deletes goes to
  that one as it was, whatever the rules would say of the `CLOSE`.
- **Two names are one file when one provider says so**, which for the
  disk is the full path, compared without regard to case where the file
  system has none. Names of two providers are never compared.
- **Where there is no provider for a request**, none given or none but
  the console's, an `OPEN` fails with status 2, as for a file that is not
  there, and an `INQUIRE` says the file does not exist.
- **A `FortranIO` is as it was made**, by the second rule of
  `runtime.md`, [*What an object of the runtime is given it leaves, and
  what it makes it disposes*][]. Its providers, its rules and its
  options are given once, to its one constructor, and what does not fit
  is refused then and not at the first `OPEN` hours into a run: two
  providers of one name, a name of a provider or a condition that is not
  there. It is then safe to share between contexts on several threads
  with nothing to guard. A provider is asked by several contexts at
  once: `DiskFileProvider` keeps the snapshots that units are connected
  to under a lock, and `MemoryFileProvider` guards which files there are,
  and what one holds may be read while another context writes it.

## A provider is handed one request, by reference

`FortranFileRequest` says which file and who asks:

| It says | From |
|---|---|
| the context's input and output, and through it the context | the context the statement runs for |
| the program unit | the statement's call |
| the unit number | the statement; none for an `INQUIRE` by file |
| the file's name | the statement, without trailing blanks; empty for a scratch file |
| whether an `OPEN` asked for the file | the statement; not where the context connected a unit no `OPEN` had |
| status, access, form and the bytes in a record | what an `OPEN` said |
| the byte order asked for | the `CONVERT=` of the `OPEN`; none where it said none |
| how characters are held in bytes | one value today |
| which of the units a program starts with it is for | the unit, for the screen and keyboard; none for a file |

- **It is a value passed by reference**, so an `OPEN` allocates nothing
  for it, and a provider that passes a changed one on to another changes
  it with a `with` expression.
- **The runtime reads none of it back** and decides nothing by it.
- **The status is FORTRAN's own**, with a scratch file among its values,
  so a provider has one way to open and no second one for a file with no
  name.
- **One member says one thing today.** Later standards let an `OPEN`
  name an encoding. It is in the request now so that a provider written
  now is asked the same way then.

## A context has a name, and what else its host gives it

A program unit is the same for every context, so which program is running is
the context's to say. `FortranContextOptions` takes a `Name` and
`Properties`, objects of the host's own under names of its choosing; the
context takes a copy of both when it is made and gives them back to be read
and not changed. The runtime reads neither. A provider reaches them through
the request.

## A context has a working directory, and a name that is not full is taken from it

A program names a file as it likes, most often without its folder. The
folder such a name is taken from is the context's,
`FortranContext.WorkingDirectory`, and not the one the process is in
when the statement runs.

- **It is the options', `WorkingDirectory`, or the process's folder
  when the context is made**, read once and made full then. It is the
  same for as long as the context lives.
- **A request carries the name made full beside the name as given**,
  `FullName`. The provider of the disk opens, looks for and deletes by
  the full one, and gives it as what the file is known by; a rule of a
  folder from the root is asked by it. The name as given is what a
  message says, what a rule of no root is asked by, and what a
  provider of files that are not the disk's knows a file by.
- **Nothing below the context makes a name full**, so nothing below it
  depends on the process: two contexts of one process may each have a
  folder of their own.
- **A name is made full by joining text**, with nothing asked of the
  system, and the context keeps the last one it made: a statement asks
  for its file's more than once, and a program often asks about one
  file again.
- **A command the program has the system run starts in the context's
  folder**, where the files it names are.
- **Measured before it**, by the system's calls counted on a hosted
  machine: a name made full by the process's folder asks the system
  where the process is each time, and one of the reference sources'
  test families, which asks 468,000 times whether a file is there,
  made 981,000 such calls of 1,580,000 in all.

### Trade-offs taken with a working directory

- **A context does not follow the process to another folder.** A host
  that changes the process's folder while a context lives, and means
  the program's names to follow, gives the context its folder by the
  options instead. Following would cost every statement that names a
  file a call to the system, and one name would stand for two files
  in one run.

## What a provider gives is one opening's own

A `FortranFile` is bytes read and written at a position, and a provider
gives a new one for each `OPEN`, also where the bytes behind two are the
same, so that a file can keep what its request said. It is called once for a
record that is unformatted and once for a block read or a line written that
is formatted, and never for an item. Two members go beyond bytes at a
position:

- **`Flush` hands on what a file still holds**, and does nothing in a
  file that holds nothing back, which is every one the runtime has but a
  stream's. `FortranIOContext.Flush()` calls it for every connected
  unit; it is a host's to call between two calls into a program, since
  FORTRAN 77 has no statement for it.
- **`CanSeek` says whether positions mean anything to the file.** A file
  that cannot seek takes bytes in the order they come:
  `input-output.md`, [*The screen and the keyboard are files that cannot
  seek*][].

**A provider is extended by wrapping it**, since those of the runtime are
sealed. Two classes hand everything on to what they wrap, and a host
derives from one and overrides what it wants done before or after:

- **`DelegatingFortranFileProvider` wraps a provider**: an `OPEN` logged,
  a name changed, some requests refused.
- **`DelegatingFortranFile` wraps a file**, which a wrapping provider puts
  around what the other opened: the bytes of every record counted, or
  checked. It adds a call for a record or a block, never for an item.
- **A wrapped provider and the bare one are two to the runtime**, which
  takes two names for one file only where the same provider opened both.
  A host gives a `FortranIO` the one it means.

## How a file is treated is said once, by the `FortranIO`'s options and rules

`FortranIOOptions` says which provider is the default, how a file is read,
what may be done to it, how long it is kept, a buffer, and the rules that
say otherwise for some files. It holds nothing but text, numbers and names
of values, so that a host's settings bind to it as they stand:

    "FortranIO": {
      "MemoryMode": "Snapshot",
      "Rules": [
        { "Path": "data/**", "MemoryMode": "Mapped", "Access": "CopyOnWrite", "MemoryRetention": "UntilCleared" },
        { "Status": "Scratch", "Provider": "MemoryFileProvider" },
        { "Condition": "LoaderOnly", "Access": "Read" }
      ]
    }

- **A rule says which files by what can be written down**: a pattern of
  the name, the status, the program unit's name, the unit number,
  whether an `OPEN` asked for the file, the access method, the form and
  the tags of the context. Each is left out or has to hold, so a rule
  that says none takes every file.
- **A pattern has `*` within a folder's name, `**` for any number of
  folders and `?` for one character**, and `/` and `\` are one. One from
  the root is matched against the name made full, so that a file is
  taken however a program spells its path; any other against the name as
  given. Case counts as it does to the file system of the machine. The
  matching is the runtime's own few lines and refers to no package.
- **What cannot be written down has a name**: a rule's `Condition` names
  a function of the request a host gives the `FortranIO` in code, under
  that name. So a settings file still holds every rule, and nothing a
  function could decide is lost.
- **A rule then says how its files are treated**: the provider, where it
  is not the default, how a file is read, what may be done to it, how
  long it is kept, a buffer, and the order of the bytes of its numbers.
  What it leaves out is as the options say, so a rule says only what is
  different.
- **The first rule that takes a file decides**, and the options where
  none does. A file is treated as it was when it was opened.
- **An `INQUIRE` by file says nothing but the name**, so a rule that asks
  for a status, an access method, a form or a unit does not take it, and
  it goes where the other rules send it. A rule that sends files to
  another provider by what only an `OPEN` says sends an `INQUIRE` of the
  same file elsewhere.
- **Who opens a file is often not who the host has in mind:** in the
  reference sources a few routines open nearly every file for all the
  others. A condition on the library or on the context tells more than
  the program unit.
- **The byte order of the options is the last asked, and a rule's the
  first**, with what an `OPEN` and the context say between them:
  `input-output.md`, [*An unformatted file of the other byte order is
  read and written*][].

## A context has a tag, and a rule may say which tags it is for

Contexts given one `FortranIO` are treated as groups so, and still share
what is held of a large file between them, where a `FortranIO` for each
group would hold it once for each.

- **A context's tag is given when it is made**, `FortranContextOptions.Tag`,
  and a rule's `Tags` are those of the contexts it takes. A rule with
  none takes every context, tagged or not; one with some never takes a
  context with none.
- **The rules of a tag are found once**, the first time a context of it
  opens a file, and an `OPEN` goes through those alone: what a tag costs
  an `OPEN` is finding them again by the tag, one lookup, and a context
  with none costs nothing.
- **A request says the tag, and so does a file's closing**, through the
  context's input and output, for a condition or a handler to use.

## A file is held for the rule that took it

Two rules that take one file hold it each on its own, as each says: one as a
snapshot and one mapped, or each kept from changes. A file changed in memory
alone is then its rule's: two groups kept from changes by two rules each
have their own copy, and the contexts of one rule share one. A file a
program made, or deleted, is so for the contexts of its rule, and as it is
where it is for the rest. What two rules' holdings of one file do to it is
the system's to order, as for any two handles on one file. Who has a file is
still counted once for the file, whatever rule took it, so `Share` holds
across rules.

## A disk file has a buffer of 16 KB, unless it is given another or none

`BufferSize`, in the options or a rule, is the bytes of the blocks held in
memory in front of a file read from the disk with nothing else held of it,
`BlockBufferedFile` over the bare handle: 16,384 unless set, and zero for
none, where every record is a call to the system. What a unit reads comes from a
block that is held, and what it writes goes into one and reaches the file
when the block is wanted for another part of the file, at a flush and
when a unit on the file is closed.

- **A file has one buffer, the `FortranIO`'s, and every unit on the
  file reads and writes through it**, of whichever context: each sees
  at once what another wrote, whether or not it has reached the file.
  A unit holds its place in the file and nothing of the file. The
  buffer is found by the provider and what the provider knows the
  file by, and not by the rule that took the file: two rules that take
  one file give its units one buffer, of the size the first to open
  it was given.
- **What is written is whole in the file** when a unit on it is
  closed, at a `FLUSH` of a unit on it, at `FortranIOContext.Flush()`
  for the files of one context, which is also what a program that
  ends itself by `STOP` or `EXIT` does first, at `FortranIO.Flush()`
  for every file of every context, and when the `FortranIO` is
  disposed. The file
  and its buffer go with the last unit on it.
- **A unit that comes to a file already held finds it there**: an
  `OPEN` of it as new fails, one that replaces it empties it for every
  unit, and where it was only read so far and this unit writes it, it
  is opened again to be written with what is held kept.
- **The units take turns, by a lock of the file's**, which a unit
  alone on its file takes too: a second may open the file while the
  first is in the middle of a record.
- **A context that is dropped and never disposed loses nothing.** What
  it wrote is in the file's buffer, and its units' finalizers count
  themselves and do no more; whoever next opens, closes or flushes
  through the `FortranIO` gives up what they had, on a thread that can
  be told of a file that cannot be written.
- **A scratch file has a buffer of its own**, the provider's: it is no
  other unit's.

- **The blocks are of 1,024 bytes and need not lie together.** A program
  that reads a record, changes it and writes it back, and looks at
  records elsewhere in between, has each of them in a block of its own,
  and turning from reading to writing costs nothing. The platform's
  buffered stream holds one stretch of a file and empties it whenever a
  program moves or turns: given to such a program it was slower than no
  buffer.
- **A block may hold only what was written to it.** A small write
  somewhere new reads nothing from the file first, and what is written
  out when its block is wanted is those bytes alone: writes scattered
  over more places than there are blocks cost what they cost with no
  buffer, and no more.
- **Blocks that lie together in the file are written out in one call**,
  up to sixteen of them, so a file filled from its start is written a
  run at a time.
- **A read that follows the last one brings the next blocks with it**,
  four in a call, and a read elsewhere brings its own block alone: a
  file read here and there does not fill its buffer with what nobody
  asked for.
- **A read or a write of more than 4,096 bytes goes to the file as it
  is**, with what is held of that part written first.
- **Memory is taken four blocks at a time, as the file comes to need
  it**, from the platform's pool, and given back when the file is
  closed: a file opened and closed with one record read costs one such
  piece and not its whole buffer.
- **A block is found where the last one was, most often.** Failing
  that, the numbers of up to sixteen blocks are looked through, which
  lie side by side, and more are found by a table. A block's number is
  a word of the machine, so that the looking costs the same on every
  machine; a file of a 32-bit one is read and written past two
  terabytes with no buffer.
- **The file's length is asked once and counted from then on**: a unit
  written in sequence says where its file ends after every record, and
  that costs no call where it ends there already.

Measured on hosted machines, three rounds of 300 pairs, each against
the same with no buffer:

| | Intel Xeon Platinum 8370C | Neoverse-N2 |
|---|---|---|
| `RecordRewriteTrials`: a record read, changed and written back thirteen times before the next, a record at the start of the file looked at between | 0.18 | 0.16 |
| `DiskBufferTrials`: a line of 40 characters written in sequence | 0.17, and 0.25 in one round | 0.12 to 0.16 |
| `DiskBufferTrials`: a record of 1,024 bytes read by number, the file within the buffer | 0.17 | 0.15 |

`BlockLookupTrials` says where the looking through gives way to the
table, by a read of a block that is held and is not the last one, against
the same among sixteen blocks:

| Blocks held | Found by | AMD EPYC 9V74 | Neoverse-N2 |
|---|---|---|---|
| 32 | looking through | 1.10 to 1.11 | 1.13 |
| 64 | looking through | 1.42 to 1.43 | 1.40 to 1.42 |
| 128 | the table | 1.04 to 1.06 | 1.03 |
| 1,024 | the table | 1.06 to 1.07 | 1.04 |

The reference sources' test families say what it is for. Their reads
and writes, taken down as they were made and made again against blocks
of sixteen in all, 16 KB, come to this many calls to the system for each
one made with no buffer: 0.03 to 0.09 for four families that fill or
search a file record by record, 0.23 and 0.31 for two that open
thousands of files and read little of each, where half of what is read
is read for the first time.

### Trade-offs taken with a buffer

- **It is one `FortranIO`'s.** What is written reaches the file when a
  block is wanted, at a flush and at a close: until then another
  program does not see it, nor does a unit of another `FortranIO`,
  which by their making do not know of each other. With no buffer the
  system orders what they all do, which was never a promise of the
  runtime's. A process that is ended without its `FortranIO` disposed
  loses what had not reached the file. A host that needs every record
  in the file at once gives the file no buffer, by a rule or for all.
- **It is there unless a host says otherwise.** The tests of the
  reference sources, 400 programs, ran on hosted machines in 0.95 and
  0.99 of the time they took with none, and the one that writes most in
  0.41 and 0.83, one run of each on each of two machines; and with none,
  two units on a file see each other's records only because the system
  orders them.
- **Two names for one file are one buffer only where the system says
  they are one file**, [*The operating system is asked which file a
  file is, and believed only where a few rules say*][]. Anywhere else a
  link gives a file two buffers, as it gives it two of whatever else a
  `FortranIO` holds of a file.
- **Every read and write takes the file's lock**, a unit alone on its
  file too. Measured on the Neoverse-N2, against the same buffer as
  one unit's own with no lock: a line written 120 ns where it was
  106, a record read 76 where it was 61 to 63, some fifteen
  nanoseconds a read or a write, where the call to the system it
  saves is five hundred and more.
- **The file's length is not asked again.** A file another program
  makes longer while a unit has it with a buffer is as long as it was
  to that unit.
- **A block is written out when it is wanted, not when it is full.**
  A file of more places written to than blocks held is written in more
  calls than it would be with a larger buffer, which the size is for.

## A `FortranIO` knows every file a unit has open through it, and a host sees them as its `FileEntries`

Every `OPEN` takes the unit's place among those that have the file, of any
context, and every `CLOSE` gives it up, whether the file is held in memory
or is the provider's own handed to the unit. That is what lets an `OPEN` be
refused for who else has the file, and what lets a host see what is open.

- **`FileEntries` lists every file open and every file kept**: one entry for
  the units that have a provider's own file, one for each file held in
  memory, and one for each file a program deleted that is kept from
  being found. A file treated in two ways is two entries. The screen
  and keyboard are no file of the `FortranIO`'s and are not among them.
- **An entry says which file, how it is held, what a program did to it,
  how many units have it, and whether it is kept**, as of the moment it
  was given. It keeps nothing alive.
- **An entry is opened to be read**, `TryOpen`, as a `FortranFile` that
  cannot be written, as the platform's archive gives a stream for each
  of its entries. One held in memory is counted among its file's units
  until it is disposed, so what it reads is not given back under it;
  one that is the provider's own is read through a file the provider
  opens for it, which holds nothing.
- **What is kept is let go through it**: `Release` lets go of one file
  no unit has, and is refused for one a unit has; `Clear` lets go of
  everything no unit has. A file a program deleted is found again once
  it is let go.
- **An enumeration walks a copy** taken when it begins, so it never sees
  a list half changed. An entry may be out of date by the time it is
  used, and one let go meanwhile is opened no more. Reading a file a
  program writes at the same moment gives what is there, which is the
  host's to see to.
- **Both are abstract classes**, `FortranFileEntryCollection` and
  `FortranFileEntry`, as the platform's `TimeProvider` is and
  `FortranHeap` is: a host derives a stand-in for its own tests, and a
  member can be added later without breaking one.
- **Each context keeps its own units**, which a host's listing reads,
  so that an `OPEN` writes nothing another context's `OPEN` reads. A
  record of a unit that let go is kept for the next `OPEN`, so that an
  `OPEN` makes nothing, and a listing copies what it needs out of the
  records while they are its.

## What a name stands for to a statement is a connection, and a context asks a `FortranIO` for nothing else

An `OPEN` or an `INQUIRE` asks once, `TryResolve`, and is given what the
name stands for there, or nothing where no provider takes the file, which a
context's own `FortranIO` leaves to the shared one so. Everything after that
is asked of the connection: whether the file is there, whether it is the
file another stands for, to open it, to close it and to delete it. FORTRAN's
own word for what an `OPEN` makes between a unit and a file is a connection,
and this is that seen from the `FortranIO`'s side.

- **It was five things passed back and forth.** A context was given a
  provider and a treatment, worked out the file's identity itself, and
  handed all three back with a list of its units to have the file
  opened, taking a record of its hold in return; it kept the provider on
  each unit to tell one file from another, and the treatment to say the
  request again at a `CLOSE` that deletes. Half of what a `FortranIO`
  does was done by its caller, and what it is made of, providers,
  treatments and its count of units, showed there.
- **Each type has one thing to say about a file.** A provider is where
  bytes come from; a `FortranFile` is the bytes of one that is open; a
  connection is what a name means to one unit, and that unit's hold;
  an entry of `FileEntries` is what a host sees of a file over every
  context, which it may read and not change.
- **The file is the provider's own object, and the connection's to
  dispose.** A connection opens it, and a read or a write is a call on
  the file with nothing between, as before. Disposing the connection
  disposes the file and gives back the unit's hold on it, in one call,
  whether a file was opened or not: an `INQUIRE` and an `OPEN` that
  fails have a connection and no file, and a `CLOSE` that deletes needs
  the connection after the file is gone. So it could not be the file's
  to end, and a caller with two things to end in the right order had a
  way to end one and not the other.
- **A connection is made for one statement and never given again.**
  They were kept and given again at first, so that an `OPEN` made
  nothing. But an `OPEN` makes a unit and a file besides, and an
  `INQUIRE` its strings, so one small object more was all that was
  saved; and what it cost was a disposed connection that could come
  back as another file's, which is what kept it from being disposable,
  and a `FortranIO` of a context's own kept alive by connections that
  waited.
- **Two connections are asked whether they are equivalent, and are not
  compared as equal.** `IsEquivalentTo` says that they are of one file,
  which is less than that they are one: each is a unit's own with what
  that unit may do and a file of its own to dispose, so a list that
  takes one out by equality would take out another unit's. A scratch
  file's is equivalent to none, itself among them.
- **The screen and the keyboard are connections too**, which their
  provider opens as they are: nothing of them is held or counted.

## What a provider knows a file by is a `FortranFileIdentity`, asked once for a statement

A provider says what a file is known by, `Identify`, and a `FortranIO`
counts, shares and holds the provider's files by what it says: who else has
a file, its buffer, its copy in memory and its snapshot are each found
under it, and so is whether a unit is connected to the file already.

- **It is a value of its own, which says itself when two are one file.**
  Two known by their names are equal where the names are, as they are
  spelled, or with no regard to case where the provider does not tell two
  spellings apart, which the disk's does not on Windows and macOS. No
  copy of a name in capitals is made to compare by.
- **It can carry what the operating system knows a file by**, a volume
  and the file's number there. Two such are equal where the system knows
  them as one file, whatever their names, and one of each kind are never
  equal, so a provider gives the files of one place all of one kind.
  The disk's gives one where the system is relied on for the file, [*The
  operating system is asked which file a file is, and believed only where
  a few rules say*][], and the full name anywhere else, where two paths
  to one file are two files.
- **The provider is asked once for a statement.** The connection keeps
  what it said, and everything the statement does with the file goes by
  that: a statement is never told two things of one file, and an answer
  that costs a call to the system is paid for once.
- **The name is kept to be shown.** A host that lists the files reads it
  where nothing else names a file.

## The operating system is asked which file a file is, and believed only where a few rules say

`SystemFileIdentity` asks the system which file an open file is, or a
name, and gives a `FortranFileIdentity` of the volume and the file's
number there, which every name of the file leads to, a hard link's and a
symbolic link's among them. Where the system does not say, or is not to be
relied on, it gives nothing and the file is known by its name. The disk's
provider asks it of a name, and a connection of the file it has opened,
[*A file read and written where it is is opened first, and the open file
asked which file it is*][].

- **The calls are the systems' own, in one place.** The platform has no
  call that says which file a file is, so `Interop` holds the calls of
  each system's library with where each has its answers: `statx` on
  Linux, which is one layout on every processor, `fstat` and `stat` on
  macOS and FreeBSD, and on Windows the file's number of 128 bits, of an
  open file. Nothing else calls `Interop`, and nothing is there that the
  platform has a call for. A system whose library has not the call is
  found out once, and its files are known by name from then on.
- **The rules are few, and a file system that is not named in them is
  not relied on.**

  | System | Relied on |
  |---|---|
  | Windows | a file Windows gives the long number of, which it gives of none on FAT or exFAT; one on another machine only where the share speaks SMB 3 or later |
  | macOS, FreeBSD | a file system the system says is the machine's own, and that is not FAT or exFAT |
  | Linux | ext4 and its elders, XFS, Btrfs, ZFS, a file system in memory, and the one of layers a container's files are on |

  A file whose number is zero is known by its name anywhere: zero is
  what a file system says that has none to give.
- **Why these.** FAT and exFAT have no links and make a file's number up
  while the file is open, so there is nothing to gain there. A file
  system kept by a program says whatever the program does. One on
  another machine says what its mount was told to: on Linux, a share
  mounted to make its numbers up took a hard link for another file.
  Linux tells a share's version only as 1 or later than 1, and macOS not
  at all, so only Windows goes by it.
- **Tried on each**, on hosted machines and one FreeBSD: NTFS, ReFS and
  a share of the machine's own on Windows, x64 and Arm64; APFS and HFS+
  on macOS, Arm64 and x64; ZFS, UFS and memory on FreeBSD; and on Linux,
  x64 and Arm64, ext4, XFS, Btrfs, memory, layers mounted by hand and
  inside a container with each of two C libraries, and, though not
  relied on, a file system kept by a program, NFS, and a share with the
  server's numbers. Every one knew a hard link and a symbolic link as
  the file, another file as another, and an open file the same after it
  was written; and asking by a name agreed with asking the open file. It
  works the same in a program compiled ahead of time.

### Trade-offs taken with what the system says

- **A volume keeps what it was first found to be.** What kind a file
  system is is asked once for each volume on Linux, macOS and FreeBSD
  and kept until the process ends, since asking costs 12 to 33 times an
  opening on some. A volume taken away whose number the system gives to
  another of another kind is taken for the first.
- **Windows is asked by what protocol a file is reached for every file.**
  A share shows the serial number of the volume behind it, so the number
  does not tell a volume from the same one reached over the network. The
  call goes to no other machine, and costs about what asking which file
  it is does.
- **A name on Windows is opened to be asked.** Windows says which file
  only of an open one, so asking by name costs about an opening there,
  where on the others it costs a fifth of one. A name too long for the
  system's own call is not opened, and that file is known by its name.
- **A share's version stands for what its server does.** A server may
  speak a late version and still make its numbers up; one that says zero
  is caught, and one that repeats a number for two files open at once is
  not.
- **Not tried:** a kernel older than the hosted machines', a server that
  gives no numbers, and ZFS on Linux, which is relied on by what it does
  on FreeBSD.

## A file read and written where it is is opened first, and the open file asked which file it is

`UseSystemFileIdentity`, in the options or a rule, has a file of the
disk's known by what the system knows it by, and is on unless set. An
`OPEN` of a file that is read and written where it is, with nothing held
in memory, opens the file before it is known which file it is, asks the
open file, and only then counts the unit among those that have the file
and looks for the file's buffer. Everything else asks by the name: an
`INQUIRE`, which opens nothing, and a file held in memory, mapped or only
read.

- **Asking an open file is cheap everywhere, and asking a name is not.**
  Measured on hosted machines, each figure the middle of 15 rounds of
  400 in one process, as a share of opening a file and closing it there:

  | System | An open file asked | A name asked |
  |---|---|---|
  | Linux, x64 and Arm64 | 0.13 to 0.24 | 0.24 to 0.30 |
  | macOS, Arm64 and x64 | 0.03 to 0.06 | 0.09 to 0.18 |
  | Windows, x64 and Arm64 | 0.07 to 0.18 | 0.65 to 1.24 |

  Windows says which file only of an open one, so by name every `OPEN`
  there would cost nearly two.
- **An `OPEN` and a `CLOSE` cost no more for it.** `DiskOpenCloseTrials`,
  on hosted machines, three rounds each, against the same file known by
  its name with no buffer: known by the system 0.92 on an AMD EPYC 9V45
  and 0.99 on a Neoverse-N2 under Linux, 0.87 and 0.84 on Windows, x64
  and Arm64, and no difference told on an Apple M1; with the buffer as
  well, 0.98, 1.09, 0.91, 0.87 and no difference told. Opening first
  takes the place of asking whether the file is there, which is why it
  is the faster on most.
- **A file an `OPEN` makes is known as the system knows it from the
  start.** Asked by name it was not there to be asked of, and the next
  `OPEN` of its name, finding it there, would take it for another file.
- **A file that is to be replaced is emptied only once nobody else is
  found to have it.** It is opened as one that may be there, and made
  empty after the unit is counted, so an `OPEN` that is refused for who
  else has the file leaves the file as it was.
- **Where the file cannot be opened so, nothing is different.** The
  opening that follows finds the same, and says it as it always did: a
  file that is not there, one that may not be written, one the system
  holds for another.
- **One call says which file a name is and whether anything has it.**
  The system, asked which file a name is, says with it one of three
  things, `FilePresence`: that the name is there, which it says of a
  file it is not relied on for as of any other; that nothing has it;
  or neither, where the call fails for another reason. Only then is
  the provider asked whether the file is there.
- **A folder is there, as a file is.** The system says so of a name it
  is asked of, and the reference compiler's `INQUIRE` says so, so the
  disk's provider says so too where it is the one asked: the answer
  does not turn on who gave it.
- **What the system says comes first, whatever names are held.** A name
  that has come to stand for another file while a unit had the first is
  known for the other file.

### Trade-offs taken with opening first

- **A unit that comes to a file with a buffer opens it once more than it
  needs**, to ask which file it is, and closes it again: the buffer has
  the file open already. What is left of the plan has the table of names
  that would save it, [*What is left of knowing a file by what the
  system knows it by*][].
- **An `INQUIRE` of a name costs an opening on Windows**, which says
  which file only of an open one. `DiskInquireTrials`, on hosted
  machines, three rounds each, an `INQUIRE` of a file that is there
  against the same with files known by name: 1.44 on Windows on x64,
  where it was 2.44 while the system was asked twice; 0.97 on an AMD
  EPYC 9V74 and 0.91 on a Neoverse-V3 under Linux, and no difference
  told on an Apple M1. Of a name no file has it is the faster on all
  four, 0.68 to 0.73 against 0.75 to 0.77 on the EPYC.
- **A file held in memory, mapped or only read is asked of by name**,
  which on Windows opens it once more.
- **A file made by an `OPEN` that is then refused is left, empty.** The
  unit is counted after the file is opened, so one refused for who else
  has the file has made the file already, where the name was of none.
  Nobody else can have a file that was not there, but for one known by
  its name that was taken away while a unit had it.
- **A file that exists only in memory is known by its name.** One a
  program made under `CopyOnWrite` is on no disk to be asked of; where
  a file of that name is put on the disk meanwhile, the two are two.

## A `FortranIO` is an interface of two calls, as small as a heap's

`IFortranIO.TryResolve` gives an `IFortranFileConnection`, and a context,
its `Local` and its constructor take the interface: an input and output that
is a host's own from the ground up implements those two and derives from
nothing. `FortranIO` is the runtime's own, providers and rules.
`IFortranIO.Flush` writes what is held of each file to where the file is,
and does nothing unless an implementation says otherwise, as a stream's
does that holds nothing: a host or a context that has only the interface
asks it of whatever is behind.

- **Most hosts want a provider and not this.** One that has files of
  its own to give, a store, an archive, a network, writes an
  `IFortranFileProvider` and gives it to a `FortranIO`, which then
  holds, shares and synchronizes those files as its rules say. An
  `IFortranIO` is for what decides otherwise which file a name is and
  how it is had: another policy whole, or a stand-in that records what
  a program opened.
- **A connection says the byte order its input and output would have.**
  It is the last of the four places an `OPEN` asks, `input-output.md`,
  [*An unformatted file of the other byte order is read and
  written*][], and the connection's to say, a context not knowing which
  of two answered.
- **Two connections are compared by asking one of them**,
  `IsEquivalentTo`, and what an identity is is its giver's to say.
  The runtime's own compares the provider and what the provider knows
  a file by, [*What a provider knows a file by is a `FortranFileIdentity`,
  asked once for a statement*][].
- **`FileEntries` is not on it.** A context never lists files; a host
  does, and has the class it made.
- **Measured**, three runs against the runtime before any of this,
  interleaved, each a ratio to a provider's own file opened and
  disposed: an `OPEN` and a `CLOSE` 5.46 to 5.52 where they were 5.07
  to 5.47, and an `INQUIRE` by file 2.22 to 2.25 where it was 2.02 to
  2.19. That is some thirty nanoseconds a statement, the one object
  made, and under what the tool takes for a finding. With connections
  kept and given again the two read level with before. Reading and
  writing records are as they were.

## Who else may have a file is a setting, `Share`

`FortranFileShare` is beside `FortranFileAccess` as the platform's
`FileShare` is beside its `FileAccess`, in the options or a rule:

| `Share` | While a unit has the file |
|---|---|
| `ReadWrite`, unless set | anyone may have it, to read and to write |
| `Read` | others may have it only where they do not write it, and the unit has it only where nobody else writes it |
| `None` | nobody else may have it, and the unit has it only where nobody else does |

- **It is asked of every unit, of every context, given one
  `FortranIO`**, both ways: an `OPEN` is refused where a unit that has
  the file forbids it, and where it forbids a unit that has the file. It
  fails with 13, as a file another program holds that way does on
  Windows.
- **A unit writes the file where what it writes reaches it.** One under
  `CopyOnWrite` writes nothing there, and is a reader to `Share`.
- **A file read from the disk with nothing held is opened so by the
  operating system too**, which holds it against other programs; a file
  held in memory is held against the units of the `FortranIO` alone.
- **A scratch file is no file another unit can ask for**, and holds
  nothing against another.
- **FORTRAN 77 has a file connected to one unit at a time**, and `None`
  is that. The runtime lets several units have a file unless told, as
  the reference compiler does.
- **What it costs is paid only where it is said.** Each file has one
  number of four counts, how many units, how many write, how many share
  only for reading, how many with nobody, which an `OPEN` checks and
  counts itself into in one atomic exchange and a `CLOSE` takes itself
  off in one addition, so that nothing is made and nobody waits for a
  lock. Where neither the options nor a rule says `Share`, nothing can
  be refused, and nothing is counted. A unit's count is taken before the
  file is opened, so two `OPEN`s at once cannot both pass, and taken off
  again where the file cannot be opened.

An `OPEN` and a `CLOSE` with nothing between them, of a provider that
holds nothing, the least of seven runs of 100,000, six rounds of each
build in turn against the one before the table:

| Nanoseconds an `OPEN` and `CLOSE` | Before | Without `Share` | With `Share` said |
|---|---|---|---|
| one context | 600 to 825 | 1,155 to 1,221, once 440 | 880 to 1,430 |
| eight contexts, a file each | 1,363 to 1,794 | 1,946 to 2,574 | 2,729 to 3,097 |
| eight contexts, one file | 1,166 to 1,554 | 1,449 to 2,249 | 3,543 to 4,541 |

- **A program pays this once a file**, not for a record, and opens its
  files and then reads; a record read from a file in memory is some 60
  ns, and a file on the disk takes some microseconds to open.
- **One context's figures are of two kinds**: most runs some 0.4 µs
  above the build before, and one below it. What an `OPEN` now does adds
  less than that, which a run with neither the record nor the count
  showed at 833 to 869; the rest is how the longer path is compiled
  from one run to the next, which these runs do not settle.
- **Eight contexts on one file contend for its count** where `Share` is
  said: they share one number, and each exchange that loses is tried
  again. Before the count was one number, one lock for every file made
  them 3 to 4 times as slow, and a list for each file under a lock of
  its own 6 to 9 times.

## One provider of the disk is one account of it

Two disk providers in one `FortranIO`, each given some of a disk's files by
the rules, would each keep their own files in memory and know nothing of the
other's: a file that reached both, by two spellings say, would be two files,
one written in memory and one on the disk. With one, a file is one file,
every unit on it has the one copy, and it is treated as it was when it was
first opened. The rules say how the one provider treats a file, and which
provider a file is from where they are of different kinds: a disk, memory, a
host's own.

## A host is told when a unit is closed, and has the file to read

`FortranIOContext.FileClosing` is raised for every unit that is closed,
before its file is: by a `CLOSE`, by an `OPEN` that connects the unit to
another file, and for every unit still connected when the context is
disposed. It is of the context and of no provider, so it is the same for a
file on disk, one kept in memory, and a stream a host mounted.

- **A handler is told which unit, which file and which program unit**,
  whether the file is gone with the closing, deleted or scratch, and
  whether this is the last unit on what is behind it, as far as the
  file's provider says; and it has the file as a stream to read, from its
  start, for as long as the call lasts.
- **It is what makes letting go at a close the rule that can be kept.**
  A host that wants what a program wrote takes it here, at the moment
  the program is done with it, and nothing need be kept for it.
- **It is passed a value by reference**, as a provider is passed a
  request, so a `CLOSE` allocates nothing for it, and with no handler
  costs one test more.
- **A handler runs on the program's thread, inside the statement.** The
  program waits for it, it is not to use the context's units meanwhile,
  and an exception it throws comes out of the call into the program and
  is no status of the statement. The file is closed all the same. What
  a context that is disposed does where one throws is in `runtime.md`,
  [*What an object of the runtime is given it leaves, and what it makes
  it disposes*][].

## A `FortranIO` that is synchronized makes the third rule exact

`FortranIOOptions.IsSynchronized`, off unless set, says it of every file
opened through it: a read sees each write to the file whole, of whichever
context, and two writes to it come one after the other. The rules named
here and in the table are the four of `runtime.md`, [*What several
threads may do at once is one boundary*][].

- **Each file has a sequence**, kept beside its count of units, so that
  every unit on it, of any context, has the same one. A write takes the
  file's lock and makes a number odd while it is under way and even
  after; a read takes no lock, takes the number before and after, and
  reads again where it was odd or changed. Readers never wait on each
  other.
- **It is put around a unit's file**, whatever provider gave it, so a
  disk's file, memory, a mount and a host's own provider are all
  exact the same way, the disk's between contexts and not only as the
  system orders it. It guards what a file holds and not where it lies:
  that a read never reaches memory given back each kind of file sees to
  already, as the first rule says, so the sequence only has a read that
  overlapped a write read again.
- **A file that sees to it itself is left as it is**,
  `FortranFile.IsSynchronized`: a stream's unit, whose every read and
  write is whole under the stream's lock. So is a file only read, under
  `Read`, which nobody in its entry writes, and a scratch file, which
  is one unit's.
- **Off it costs nothing**: no file is put inside another, and an
  `OPEN` asks one field it was asked before. On, a record read and
  written costs, with nobody else on the file:

  | A record of 64 bytes | Read | Written |
  |---|---|---|
  | of a file in memory | 1.21 to 1.23 | 1.41 to 1.51 |
  | of a file held by the `FortranIO` | 1.22 to 1.25 | 1.41 to 1.43 |

  Those are three runs each of `SynchronizedFileTrials`, the same
  file not synchronized the baseline. Full fences cost 1.35 to 1.49 a
  read and 1.65 to 1.76 a write: on x86 and x64 loads keep their order
  with loads and stores with stores, so there a sequence needs only
  volatile reads and writes, and the fences are elsewhere alone. There
  they are the fence that orders loads where a record is read and the
  one that orders stores where it is written, which is all a sequence
  asks and less than a full fence; what they cost on such a processor
  is not measured yet.

  A read while another context writes the same file waits for the
  write, where it would have read half of it; with a record of 64 KB
  written over two thousand times while it was read, a read that is not
  synchronized found it torn 28 to 75 times, and one that is never.
  The sequence is the file's, so a write to any record has a read of
  another made again: with another context writing the file without a
  pause, a read took 466 to 536 ns where it took 146 to 223.
- **It is said of one file through one `FortranIO`.** Two files are not
  ordered with each other, and another program, or another `FortranIO`,
  that writes the file is the system's to order.

| What is shared | The first rule | Written by several |
|---|---|---|
| Bytes a host mounts to be read only | holds | not written |
| A snapshot of a file | holds | as the third rule says; not written under `Read` |
| A file under `CopyOnWrite`, however it is held | holds: what it leaves when it is first written is kept while another unit may be in it | as the third rule says |
| A disk file mapped into memory | holds, unless another program makes the file shorter | as the third rule says; not written under `Read` |
| A file kept in memory, in either layout | holds | as the third rule says |
| A stream mounted once, shared by every unit on it | holds: each read and each write is whole under the stream's lock, one for both where it can seek and one for each way where it cannot | as the third rule says |
| Any file through a `FortranIO` that is synchronized | holds | exact: each read sees a write whole, and two writes come one after the other |
| A `FortranIO` that is the own of several contexts, `Local` | holds, as the shared one does: each context keeps its units in it in a list of its own | as the third rule says |
| A disk file | holds, by the operating system | as the third rule says |
| A disk file with a buffer | holds | not to be open twice while one of the two writes it |
| The providers and rules of a `FortranIO` | holds | fixed when it is made |
| The files of a `FortranIO`, `FileEntries`, and who has each | holds: an `OPEN` counts its unit in by one atomic exchange where `Share` is said, each context keeps its own units, and a list is a copy taken under their locks | reading a file a unit writes gives what is there |
| Disposing a `FortranIO` | excluded: no statement of a context given it may run meanwhile | a unit left connected fails at its next statement |
| A `FortranHeap` | holds: it is called from several threads at once | |
| A block of a heap's, `FortranHeapBlock` | holds: it is given back once, whichever threads dispose it | not guarded: nobody reads it while it is made longer or given back |
| Memory a host mounts in a `MemoryFileProvider` | holds: what makes it longer makes its length known last | as the third rule says |
| A stream unmounted while units have it | holds: it is disposed once, when the last of them is closed | |
| A writer or reader a host gives several contexts | holds where it is safe for several threads, as the console's are | each record whole, a line in one call, in no promised order |
| The handles of contexts, `FortranContext.Handle` | holds: one table of every context's, given under a lock and read without one | |
| `FortranFile.Null`, `FortranFile.NullConsole` and `NullFileProvider` | holds: they keep nothing | |

Each row is held by tests that run its sharers on threads of their own.
`FortranIOThreadTests` has any file, however given and held, read by
many contexts at once and written by some while others read, with
nothing read that was not written and no write lost; the rest are
`FortranIOSynchronizedTests`, the heap's, the mounts', the streams', the
context's and the console's. Each was shown to fail with what it holds
taken out, the lock or the order, but one: a stream unmounted between an
`OPEN`'s look and its taking the stream, which the provider sees to under
the stream's own lock, is too narrow a moment for a test to meet.

[*What a provider knows a file by is a `FortranFileIdentity`, asked once for a statement*]: #what-a-provider-knows-a-file-by-is-a-fortranfileidentity-asked-once-for-a-statement
[*The operating system is asked which file a file is, and believed only where a few rules say*]: #the-operating-system-is-asked-which-file-a-file-is-and-believed-only-where-a-few-rules-say
[*A file read and written where it is is opened first, and the open file asked which file it is*]: #a-file-read-and-written-where-it-is-is-opened-first-and-the-open-file-asked-which-file-it-is
[*What is left of knowing a file by what the system knows it by*]: ../planned/input-output.md#what-is-left-of-knowing-a-file-by-what-the-system-knows-it-by
[*A file kept in memory is blocks of the heap, and is never moved*]: files-in-memory.md#a-file-kept-in-memory-is-blocks-of-the-heap-and-is-never-moved
[*A file a host mounts is the host's*]: files-in-memory.md#a-file-a-host-mounts-is-the-hosts
[*The screen and the keyboard are files that cannot seek*]: input-output.md#the-screen-and-the-keyboard-are-files-that-cannot-seek
[*What several threads may do at once is one boundary*]: runtime.md#what-several-threads-may-do-at-once-is-one-boundary
[*A constructor of theirs leaves nothing to a default*]: runtime.md#a-constructor-of-theirs-leaves-nothing-to-a-default
[*What an object of the runtime is given it leaves, and what it makes it disposes*]: runtime.md#what-an-object-of-the-runtime-is-given-it-leaves-and-what-it-makes-it-disposes
[*An unformatted file of the other byte order is read and written*]: input-output.md#an-unformatted-file-of-the-other-byte-order-is-read-and-written
[*The screen and the keyboard are units 6, 0 and 5 until a file is opened on them, and are asked for as any file is*]: input-output.md#the-screen-and-the-keyboard-are-units-6-0-and-5-until-a-file-is-opened-on-them-and-are-asked-for-as-any-file-is
