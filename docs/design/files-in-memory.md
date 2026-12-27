# Files held in memory

Files that are held in memory, in whole or while they are read: snapshots,
what a program may do to a file on disk, copy on write, files a host mounts
and streams. One of the parts of the design, which [`DESIGN.md`](../../DESIGN.md) lists.

## A file on disk may be held in memory while it is read, as a snapshot or mapped

A record read from disk is a call to the system, several microseconds; from
memory it is a copy. What a file is to have in memory is its `MemoryMode`, a
`FortranFileMemoryMode`, in the options or a rule:

    new FortranFileRule { Path = "*.dat", MemoryMode = FortranFileMemoryMode.Snapshot }

- **`None`, which it is unless set, is nothing held by the provider**:
  each record is a call to the system, or goes through the file's
  buffer. The operating system keeps what it reads of any file in a cache
  of its own whatever this says, which is not what is named here.
- **`Snapshot` is a copy of the whole file, taken once.** The file is
  read into a block of its size from the `FortranIO`'s `Heap`, the
  system's unless given, aligned to a page, and closed. After that
  nothing is read from disk and every read takes the same time, which
  suits a program that uses most of a file. Contexts that open the file
  through one `FortranIO` get one snapshot between them, counted, and
  given back when the last unit is closed. What is done to the file on
  disk meanwhile is not seen through it.
- **`Mapped` has the operating system map the file**, which reads a page
  when it is first touched and shares the pages with every program that
  maps the file. Opening costs nothing by the file's size, which suits a
  large file a program uses a part of. The file stays open, shared as a
  file on disk is, and must not be made shorter by anyone meanwhile: on
  some systems a read of a page that is no longer there stops the
  process, where a read from disk would have failed a statement.
- **Either is for a file that is there already**, asked for as old or
  with no status. A file that is made, replaced or scratch is on the
  disk whatever the rules say.
- **How a file is read is all this says.** What a program may do to the
  file is another setting, below, and a file held in memory does what
  one on the disk does, only faster.
- **One that is only read is a `MemoryRegionFile`**, which is the
  contract of memory taken for a file: an address, a length, whether it may be written, and
  an owner that keeps the memory there and is disposed with the file. A
  host makes one of memory of its own the same way. It keeps no position,
  so a region that is only read serves any number of contexts on any
  threads, each with a file of its own over it, and it keeps its length:
  a write past its end is refused.
- **Neither has a limit of two gigabytes**: the region's length and a
  read's offset are `long`, and a snapshot is read a gigabyte at a call.

`DiskMemoryTrials` reads and writes records of 1024 bytes by number,
on the disk, in a snapshot and in a file mapped, three runs. Read, either
took 0.02 of the time a read from disk took, each run: 60 to 180 ns a
record against 3 to 8 µs. Written, either took 0.03 to 0.04 of a write to
disk. What opening costs, a whole read for the one and nothing for the
other, is not in those figures, nor what writing a file back costs when
it is flushed, nor a file larger than the machine's memory, which only a
mapping can hold.

## What a program may do to a file on disk is a setting of its own

`MemoryMode` says how a file is read. `Access`, a `FortranFileAccess`, says
what a program may do to it, and the two are chosen apart:

| | `ReadWrite`, unless set | `Read` | `CopyOnWrite` |
|---|---|---|---|
| `None` | the disk, a call to the system for a record | the disk; a write fails with 13 | the disk until the first write, then a snapshot taken then |
| `Snapshot` | memory, written back when the file is flushed and when a unit on it is closed | memory, one copy for every context; a write fails with 13 | memory, and never written back |
| `Mapped` | memory the system shares with the disk and writes when it will, and at once when the file is flushed | mapped to be read; a write fails with 13 | mapped to be read until the first write, then mapped as the program's own |

- **A program reads and writes unless a host says otherwise.** FORTRAN
  77 has no file that is only read, so `OPEN` cannot say it and the
  runtime does not assume it: a snapshot and a mapped file are written
  as a file on the disk is.
- **`Read` is a host's to say**, for files a program is not to change.
  A write then fails with 13, and so does making a file, replacing one,
  a scratch file, and a `CLOSE` that deletes; a file that is to be there
  and is not fails with 2, as it does anywhere.
- **Every unit on a file has the one copy of it**, of whichever context,
  so each reads what another wrote, and it is written back once. It is
  kept while a unit is connected and gone with the last.
- **What is written to a snapshot is in memory until it is written
  back**, and lost if the program stops before: that is what such a file
  is, as a buffer is. It is written back when the file is flushed,
  `FortranIOContext.Flush` or the program's own `CALL FLUSH`, and when a
  unit on it is closed, the megabytes of it that were written and no
  others.
- **A mapped file begins as one to read**, and is mapped anew, to be
  written, at the first write. One that may be written is counted
  against what the system can promise from the first, on some systems,
  written or not, and a file a program only reads is spared that. The
  mapping it leaves is kept until the last unit is closed, since another
  unit may be in the middle of it; both are of the same file, so what is
  written through either is the file's.
- **Either grows by blocks of the heap behind it.** A snapshot and a
  mapping are of a fixed length. What a program writes past that length
  goes to a `SegmentedMemory` behind it, and a read or a write is sent
  to the one or the other by its position. Nothing is moved to make
  room, so a read takes no lock, as with a file kept in memory. What is
  behind is written to the end of the file on the disk when the file is
  flushed, and stays in memory besides until the last unit is closed.
- **A file is made shorter by a length kept beside it**, as text written
  in sequence cuts its file off. The file on the disk is given that
  length when it is written back; one that is mapped when the mapping is
  gone, since some systems refuse it before.
- **Where the file on the disk may only be read**, a write to it mapped
  fails with 13, there being no mapping to write; a snapshot takes the
  write, and the `CLOSE` or the flush that would write it back fails
  with 13.

Reading a file that may be written took 1.03, 1.10 and 1.04 of reading a
snapshot that may only be read, three runs, and a file mapped 0.95, 1.11
and 1.04, against a control of 1.00: some 3 to 6 ns a record of 60 to
180, for one copy every unit shares and a look at where the file's fixed
part ends.

## Under `CopyOnWrite` a program reads and writes, and nothing it does reaches the disk

It is the third answer of `Access`, named with the platform's word for a
file mapped so, and is for the program that writes to what it was only meant
to read, for a run made to see what it would do, and for files that lie
where nothing may be written.

- **A file that is only read costs what it costs under `Read`.** One
  read from the disk is read there, a snapshot is a snapshot, and a
  mapping a mapping, until something is written.
- **At the first write the file becomes the program's own.** One read
  from the disk has a snapshot taken of it then. A snapshot is written
  where it lies. A mapping is taken anew as the program's own, where the
  system copies a page when it is first written and reads the rest from
  the file: a record changed in a file of two gigabytes costs a page.
  From there the file grows and is made shorter as one written back
  does, by blocks of the heap behind it and a length beside it.
- **A file the program makes, replaces or takes as scratch is in memory
  alone**, in blocks, so that nothing at all is written where the files
  are.
- **A file the program deletes is gone for the program and stays on the
  disk.** It is not found again, and may be made new.
- **What was written, made and deleted is gone when the file is closed,
  unless it is said to be kept**, `MemoryRetention`, below. A
  program that writes a record, closes the file and opens it again finds
  the file as the disk has it, and not the record. That is the same for
  every way of holding a file, and the price of nothing being held that
  a host did not ask to have held.
- **A host that keeps what programs did takes it afterwards, and says
  when it is done with it**, through the `FortranIO`'s `FileEntries`:
  `files.md`, [*A `FortranIO` knows every file a unit has open through
  it, and a host sees them as its `FileEntries`*][]. A `FortranIO`
  dropped without being cleared or disposed gives its memory back when
  the collector comes to it, which is told of what is held. A host that
  keeps nothing takes a file when it is closed,
  `FortranIOContext.FileClosing`.
- **A file mapped as the program's own is kept open** for as long as a
  unit has it or it is kept, and is not to be made shorter by anyone
  meanwhile.

It is the layer above of an overlay file system, over the files of any
provider, and takes no copy of a file that is mapped. Read from the
disk, a file that would be copied when written took 1.01 of a plain read
from disk, three runs, and once written 0.02, as a snapshot.

## Nothing is held in memory after its last unit unless a host says so

`MemoryRetention` is the third setting of a file on disk, and has two
answers:

- **`UntilClosed`, which it is unless set.** What the `FortranIO` holds
  of a file goes when the last unit connected to it is closed. A snapshot is
  taken anew by the next `OPEN`, and under `CopyOnWrite` what a program
  wrote, made and deleted is gone.
- **`UntilCleared`.** It stays until the `FortranIO` is told to let go,
  `FileEntries.Clear`. A snapshot that is only read stays for the next
  `OPEN`, which takes another only where the file's time or length has
  changed on the disk; and under `CopyOnWrite` what a program did stays
  so for whoever opens the file next.

One answer for every way of holding a file, so that a host need learn no
exception, and one word to look for: wherever memory may be held after a
context is done, the code says `UntilCleared`. A file written back to
the disk is let go with its last unit whatever is said, being on the
disk, and so is a mapping, which costs nothing to take again.

## What is held of a file is the `FortranIO`'s, whatever provider the file is from

The table of files, every snapshot and every file changed in memory alone,
and the heap their memory comes from, are the `FortranIO`'s, so that a
provider is a source of bytes and no more: it says whether a file is there
and which file a name is, opens it and deletes it.

- **A file held in memory is read and written through its provider.** A
  snapshot is read whole through a file the provider opens to be read,
  and written back through one it opens to be written; a file kept from
  changes is read through the provider's own until the first write. So
  a snapshot, `CopyOnWrite` and what is kept work for a file of any
  provider, of memory or of a host's own, as for one on the disk.
- **A file that takes bytes in order is read to its end to be held**,
  having no length to ask: into a block twice as long whenever it is
  full, which then lies as any snapshot does and is read at any
  position. A snapshot of one that is kept is never out of date, since
  nothing tells that it is; one read with nothing held is read to its
  end when it is opened under `CopyOnWrite`, having no position to be
  read at by several.
- **A file is mapped only from a provider whose files are the operating
  system's**, `IFortranFileHandleProvider`, which gives the system's
  handle of one; the disk's is one. Options or a rule that would map
  the files of any other are refused when the `FortranIO` is made. The
  same handle says when the file was last written, by which a snapshot
  that is kept is known to be out of date; of a provider without one the
  length alone tells.
- **A file to be only read is given so by any provider.** Where a
  provider gives one that can be written, it is put inside one that says
  it cannot, so a write to it fails with 13 as it does on the disk.
- **A `FortranIO` is disposed, and gives back everything at once.** What
  was written to a held file is written back first where it goes back,
  then every file, snapshot and kept change is given back, and nothing
  more is opened. No statement may run meanwhile, as with any object
  that is disposed, so a host disposes its contexts first: `runtime.md`,
  [*What an object of the runtime is given it leaves, and what it makes
  it disposes*][], has the order.
- **A unit left connected fails, and reads nothing given back.** Its
  file says so at its next statement, which ends with a status. Nothing
  more is asked of a read for it: a held file that is given back has no
  length, and finds out why only where a read finds itself past the
  end; a snapshot only read is told it is gone, and its file already
  looks at a flag of its own at every read. A unit's own file, a handle
  on the disk or a mapping that is the unit's, is not held and is closed
  with the unit.
- **A file is looked for in the table only where the table holds
  something**, so a `FortranIO` that holds nothing asks a provider what
  it asked before, and no more.

## A file kept in memory is blocks of the heap, and is never moved

`MemoryFileProvider` held each file in one managed array, made longer by
copying it into a larger one. Such a file stopped under two gigabytes, took
twice its size while it grew, and gave a reader on another thread whatever
the array happened to be. It is now pieces from the provider's `Heap`, the
system's unless set:

- **Each piece is twice the one before**, from 4 KB to 4 MB, the
  eleventh, and of 4 MB from there on. A small file takes little, the
  many scratch files of a test above all, and a large one is never asked
  for more than 4 MB at once, on a machine that may not have a gigabyte
  to give in one block.
- **A file that grows takes another piece and copies nothing.** Which
  piece a position is in is worked out from the position, a count of
  leading zeros for the pieces that double and a shift for the rest.
- **A piece is not moved, and not given back while the file is in
  use.** That is what lets a read go without a lock: it takes the
  length and then the pieces, and every byte below that length is in a
  piece that was there before the length was. What makes a file longer
  is done under a lock of the file's, and the length is the last of it
  made known. So a context may read a file while another writes it or
  makes it longer, and gets what was there before or after, never memory
  that is not the file's.
- **A file cut off keeps its blocks** for what is written next, and what
  lay past the new end reads as zeros when the file grows over it again.
- **The memory goes back when the file is deleted and the last unit
  connected to it is closed.** `Clear` deletes every file at once. A
  provider dropped with files in it gives their memory back when the
  collector comes to them.
- **A file of the provider's is copied out**, `TryGetContents`, where it
  was handed out as the array it lay in.
- **The pieces are a unit by themselves**, `SegmentedMemory`: a run of
  bytes that grows, read and written at any position, with how it is
  read without a lock while it grows. A file kept in memory is one with
  a name and a count of its units around it. It stands by itself so that
  it can be put after memory of a fixed length, a snapshot or a mapping,
  for a file that outgrows it: *What a program may do to a file on disk
  is a setting of its own*, above.

## Or a file kept in memory is one block, made longer as it grows

Pieces are one of two layouts, `MemoryFileProvider.Layout`, and the one a
provider has unless told. The other is `Contiguous`: the file in one block
of the heap, twice as long each time the file outgrows it. A read is then
one copy with nothing to find first, and the file's bytes lie together,
which a file handing out its bytes in place of a copy would want. What it
gives up is what pieces are for: making it longer may move it, and then the
file is copied and both blocks are held for a moment.

How it is laid out and where its memory comes from are two questions.
The second is the provider's `Heap`, so a file in one block of managed
memory is this layout over a heap of pinned arrays, when there is one,
and not a third layout.

A block that moves is given back, and a context on another thread may be
reading it. No read takes a lock for that; how the file grows keeps it
safe, by how many units are connected to the file when it does:

- **One unit connected is the one that writes**, and a context serves
  one caller at a time, so nobody else can be reading. The block is made
  longer by the heap, where it lies if the heap can, and what it leaves
  is given back at once.
- **More than one, and the block it leaves is kept.** A longer one is
  taken, the file copied into it and made known, and the old one stays
  for whoever is in the middle of it. What is kept goes when one unit is
  left to make the file longer again, or none is left at all; because the
  blocks double, it is never more than about the file's size again.
- **A unit is connected under the file's lock, and so is a file made
  longer.** Without that a second context could connect just after the
  count was read as one, take the address of the block, and have it given
  back under it. A copy for the host, which is no unit, is made under the
  same lock.
- **A read takes the length and then the block**, as with pieces: a
  block is made known before any length it has to hold.
- **A write within the file's length takes no lock either, and is done
  again where the file moved meanwhile.** A write into a block that is
  being copied to a longer one may come after its bytes were copied, and
  would be lost with the old block. The file counts its moves, odd while
  one is under way; a write looks at the count, writes, and looks again,
  and where the count is odd or has changed it writes again under the
  lock. Each side makes what it wrote known to every thread before it
  looks at the other's, the mover its count before it copies and the
  writer its bytes before it looks at the count again, without which
  each could miss the other.

Three tests hold this, over a heap that fills a block with a byte no test
writes when it is given back, and never hands it out again, so that a
read of memory given back finds that byte every time:

- units that come and go while files grow, each record holding its own
  number, find no other;
- a unit rewriting a file's first records while another makes the file
  longer finds each as it left it, over sixty files;
- the blocks a file holds are counted as units come and go.

Each was run with its rule taken out, to see that it fails: with a block
given back while shared, some 4,000 reads found the byte; with a write
not done again, one or two were lost in each run.

`MemoryFileTrials` reads records of 64 bytes by number, here and
there over a file of 64 KB, against the same bytes as one array, which
was registered with the context then and is mounted now, and writes
records of a file that long already, three runs:

| A run of 64 records | Pieces | One block | The baseline again |
|---|---|---|---|
| read, over one array | 1.06, 1.12, 1.08 | 0.90, 0.96, 0.92 | 1.00, 1.01, 0.99 |
| written, over pieces | | 0.94, 0.92, 0.93 | 1.00, 1.00, 1.00 |

Pieces cost a read some 5 ns for finding the piece. A write to one block
under the file's lock, which is how it was first built, took 1.37 to
1.43 of a write to pieces, and with no check at all 0.83; counting the
moves is what the difference between 0.83 and 0.93 pays for.

**A program can be run on real files without changing them**, by
`CopyOnWrite` over the provider the files are in, with what a program
did kept until the host lets go of it:

    var options = new FortranIOOptions
    {
        DefaultProvider = nameof(DiskFileProvider),
        Access = FortranFileAccess.CopyOnWrite,
        MemoryRetention = FortranFileMemoryRetention.UntilCleared,
    };
    using var io = new FortranIO(options, FortranHeap.Native, [new DiskFileProvider()]);
    using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, io);

It is not a snapshot that can be written: a snapshot is one copy every
context reads, and what is written is somebody's own. Whose, the host
says by how it shares the `FortranIO`: contexts given one share what it
holds, and a `FortranIO` of their own has copies no other sees. Two
names are one file where the provider says so, so a file is kept under
what makes it one file there, a full path for a disk, and under the name
a program first gave it for the host, `FortranFileEntry.Name`.

## A `FortranIO` can have no files but those its programs make

`NullFileProvider` has none, as the null device is a file with nothing in
it:

    var options = new FortranIOOptions
    {
        DefaultProvider = nameof(NullFileProvider),
        Access = FortranFileAccess.CopyOnWrite,
        MemoryRetention = FortranFileMemoryRetention.UntilCleared,
    };
    using var io = new FortranIO(options, FortranHeap.Native, [new NullFileProvider()]);

- **Under `CopyOnWrite` a file a program makes is the `FortranIO`'s**,
  held in its memory and never asked of the provider, as anything a
  program makes is there. It is for running a program without leaving
  files behind, and many at once without their files meeting, a
  `FortranIO` for each group.
- **It is kept as the settings say, and no longer.** Under
  `UntilClosed` a file made, closed and opened again is not there, since
  nothing is anywhere else. The settings are not overruled for one
  provider: a host that wants the files kept says so.
- **Under anything else it is the null device.** An `OPEN` of a file
  that has to be there fails, and one that makes a file gets
  `FortranFile.Null`, which drops what is written and is at its end when
  read, at any position, as the null device is for the reference
  compiler and `Stream.Null` among streams. A file deleted was never
  there.
- **It has nothing to map**, so a rule that maps its files is refused
  when the `FortranIO` is made, as for any provider with no file of the
  system's.

`MemoryFileProvider` is the other way to have files in memory: a disk
made of memory, on which programs make, write and delete files as on a
disk, and which outlives every `FortranIO` it is given to. A host takes
what programs left there afterwards, and has a file grow in one block
there, `Layout`, where what a `FortranIO` holds grows in blocks.

## A file a host mounts is the host's

`MemoryFileProvider.Mount` puts memory of the host's under a name, read and
written where it lies and never copied, and what the memory is says what the
file is:

    var memory = new MemoryFileProvider(heap);
    memory.Mount("kernels/planets.bsp", kernel);   // ReadOnlyMemory<byte>: a file only read
    memory.Mount("results.dat", buffer);           // Memory<byte>, or an array: a file of a fixed size

- **Memory to be only read is a file marked so on a disk.** A `WRITE`
  to it is refused as for any file that may only be read.
- **Memory that may be written is an ordinary file of a fixed size.** A
  program reads and writes it where it lies, and the host sees what was
  written at once. The file is as long as the memory to start with, and
  is made shorter and longer within it, so a sequential file written
  again from its start ends where the program left it; what lay past a
  cut is zeros when the file grows over it again, as on a disk. The host
  reads where it ends through `TryOpenRead` or `TryGetContents`. An
  array mounts so, as `MemoryStream` takes one to be written; one to be
  only read is given as `ReadOnlyMemory<byte>`.
- **A write past the memory finds the disk full**, status 28. The
  reference compiler gives the system's number for every error of the
  system's, which is why a missing file is 2 and a refusal 13, and 28 is
  the number for a disk with no room left; a real disk that fills gives
  it here too.
- **Which files there are, the host alone says.** An `OPEN` that
  replaces a mounted file and a `CLOSE` that deletes it are refused, as
  for a file that may only be read, and one that makes a file of its
  name finds it there.
- **The host takes it away, `Unmount`.** The next `OPEN` finds no file
  of that name, and a unit that has it keeps it until it is closed.
  Mounting over a file a program made takes that file's place.
- **A program that is to change what the host does not let it is given
  the file under `CopyOnWrite`**, where what it does is the
  `FortranIO`'s and the host's bytes stay as they were. So a file put
  there to start from is mounted and copied on write, and there is no
  call that copies bytes in.
- **The same memory may be mounted with any number of providers**, and
  read by any number of contexts at once; written by several, it is as
  any file shared is, under `runtime.md`, [*What several threads may do
  at once is one boundary*][].
- **The files programs make come from the provider's heap**, given when
  it is made, and are laid out as it says. One provider is both: memory
  the host mounted, and a disk of memory for the rest.
- **It holds for every medium whose files are the host's**, streams
  too, below.

## A stream a host mounts is the host's too

`StreamFileProvider` holds names, and for each one stream or what makes one:

    var streams = new StreamFileProvider();
    streams.Mount("input.txt", stream);                           // one stream, shared by every unit on it
    streams.Mount("kernels/planets.bsp", () => OpenFromTheStore()); // a stream of its own for each OPEN
    var io = new FortranIO(options, FortranHeap.Native, [new DiskFileProvider(), streams]);

- **A program reads and writes a stream where the stream lets it, and
  makes, replaces and deletes none.** An `OPEN` of a name not mounted
  that would make a file, a scratch file's among them, is refused, 13,
  and one that has to find it finds none, 2; one that makes a file of a
  mounted name finds it there, 17. A stream that is replaced is the same
  stream emptied, where it can seek and be written, and is refused
  otherwise; one is never deleted. A program that is to make files
  beside the streams is given them under `CopyOnWrite`.
- **A file is what its stream is.** One that can seek is read and
  written at any position. One that cannot, a pipe or a socket, takes
  bytes in the order they come, as the screen and the keyboard do: it
  is for formatted records in sequence, and a direct or unformatted
  `OPEN` of it is refused. A `WRITE` and then a `READ` on one unit is a
  request and its answer, since nothing marks the end of such a file
  after a write, and a read asks for no more than a line it does not
  have yet. The other end hanging up is the end of the file.
- **What makes a stream gives each `OPEN` one of its own**, disposed when
  its unit is closed: a socket is a connection for each `OPEN`.
- **One stream is shared by every unit on it**, each read and write of it
  whole under a lock. One that can seek has one lock, since a read and a
  write both move it. One that cannot has a lock for reading and one for
  writing, as a socket has two ways: a read that waits for what has not
  been sent yet holds up no write, which would be sent the question it
  waits on the answer to. A stream that cannot seek is read once, by
  whoever reads first.
- **A host does not read or write a stream while it is mounted or a
  unit has it.** The locks are the provider's, and a call of the host's
  own on the stream is outside them.
- **Whether the provider disposes a stream** is said when it is mounted,
  as a reader of a stream says, and it is disposed when it is unmounted
  and its last unit is closed, or when the provider is disposed.
- **Names are looked up with no lock**, and mounted and unmounted while
  contexts run. A name unmounted is not found at the next `OPEN`, and a
  unit that has its stream keeps it.
- **Nothing here waits longer than the stream does.** FORTRAN has no
  time to give up after, and a read of a socket waits for as long as the
  socket does; a host that wants it given up sets that on the socket,
  and the read then fails with a status.

## A context may have a `FortranIO` of its own, asked before the shared one

`FortranIOContext.Local` is none unless a host sets it, between calls into a
program:

    var streams = new StreamFileProvider();
    streams.Mount("input.txt", stream);
    var options = new FortranIOOptions
    {
        Rules = [new FortranFileRule { Condition = "Mounted", Provider = nameof(StreamFileProvider) }],
    };
    context.IO.Local = new FortranIO(options, FortranHeap.Native, [streams], mounted);

- **It takes what its rules give a provider, and the shared one takes
  the rest.** With a default provider it takes every file, and the shared
  one is asked nothing. With none, `DefaultProvider` left unset, it takes
  what one of its rules takes, and each of those rules names its
  provider, or the `FortranIO` is refused when it is made. A condition
  that asks the provider whether it has the file, as above, has what is
  mounted its own, and the rest goes on.
- **The screen and the keyboard are the shared one's.**
- **A unit keeps the `FortranIO` that opened its file**, beside its
  provider, and is read, written, closed and deleted through it after
  `Local` is set to another or to none. Setting it is a field set, and
  says where the next `OPEN` goes and nothing more.
- **One may be the own of several contexts at once**, as the shared one
  is. It counts each context's units in itself, for `FileEntries` and
  `Share`, and the shared one counts none of them.
- **A context keeps its units in each `FortranIO` it opened through in a
  list of its own there**: the shared one's in a field, and those of its
  own among the few it used, each made at the first `OPEN` through it.
  Those whose units are all closed go when another is made, so a host
  that gives each call a `FortranIO` of its own leaves none of them
  behind: fifty thousand such calls on one context left nothing after a
  collection.
- **Whoever sets it owns it**, and the context never disposes it, as
  with anything an object of the runtime is given. One
  disposed under a unit still open fails that unit's next statement with
  a status, and the unit is still closed.
- **A context with none of its own pays nothing for it.** An `OPEN` and a
  `CLOSE` took 1089 ns at the median before it and 1112 after, beside
  1100 for a copy of the build before, twelve rounds of each in turn, and
  allocate 8 bytes more, the unit's reference to its `FortranIO`. One of
  its own adds a pass over its rules.

## What a program left in a file, a host takes as a stream

`FortranFileStream` is a `FortranFile` as a stream to read, the other way
round from `StreamFile`. A file keeps no position, the unit has it, so the
stream has one of its own and begins at the file's start whatever the
program last did. It reads the file a part at a time and holds no copy, so a
file of any length is saved, sent on or handed to whatever reads a stream,
where `TryGetContents` copies it whole into an array and so stops at two
gigabytes.

- **`MemoryFileProvider.GetNames` and `TryOpenRead`** say which files
  there are and give one as such a stream, and a `FortranIO`'s
  `FileEntries` does as much for what it holds, by the names the
  programs gave.
- **The stream counts as a unit connected to the file**, so a file
  deleted while a host is saving it keeps its memory until the stream is
  disposed.

[*What several threads may do at once is one boundary*]: runtime.md#what-several-threads-may-do-at-once-is-one-boundary
[*What an object of the runtime is given it leaves, and what it makes it disposes*]: runtime.md#what-an-object-of-the-runtime-is-given-it-leaves-and-what-it-makes-it-disposes
[*A `FortranIO` knows every file a unit has open through it, and a host sees them as its `FileEntries`*]: files.md#a-fortranio-knows-every-file-a-unit-has-open-through-it-and-a-host-sees-them-as-its-fileentries
