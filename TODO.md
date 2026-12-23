# TODO

Open items for this repository that are not a ticket yet: steps
initialization could not finish, decisions deferred, manual actions still
owed. Each entry says what would close it, so it can be picked up cold. When
an item becomes real work, open a ticket and remove it from here; when it is
done, remove it. An agent that leaves something unfinished, blocked, or
undecided adds it here rather than mentioning it once in a conversation.

## Decisions pending

- [ ] **The runtime refers to a ci version of the kernel's library.**
      `Dracocephalum.Numerics` has no release yet, so
      `Directory.Packages.props` names a `-ci.` version, read from its
      owner's registry on the host: on a machine through the two files
      git ignores, `nuget.local.config` and `Build.local.props`, with
      the pattern `Dracocephalum.Numerics*`; in the pipelines through
      the action `.github/actions/read-registry` and the
      organization's secret `PACKAGES_READ_TOKEN`, which a pull request
      from a fork is not given, so that one's build cannot restore.
      That registry keeps the newest twenty `ci` versions, so the
      reference is raised before the one it names is removed. A program
      that restores the runtime's package needs the same registry until
      then. Close by: that library's first release; the reference then
      names it, and the action, the secret's use in `build.yml`,
      `docs.yml` and `big-endian.yml`, and the import of
      `Build.local.props` go.
- [ ] **The registry keeps a hundred ci versions, for now.** It kept
      twenty, and while the translator changes several times a day those
      lasted two days: the translated library pinned to one could no
      longer restore, and every build of it failed until it moved to a
      newer one. `KEEP_CI_VERSIONS` in the pipeline that publishes was
      raised as a stopgap. Close by: back to twenty, or a rule that keeps
      the versions a translated library pins, once the translator
      changes less often.
- [ ] **The plan still speaks in the reference sources' words.**
      What is in `docs/planned` was written beside the library Fortrania
      was made to translate, and says kernels, the kernel pool and the
      toolkit where a reader of this repository would say files, saved
      state and the reference sources. The rules have been reworded, and
      `docs/design` for the most part. Close by: each section reworded as
      it is next touched, or moved to `docs/design` when it is built.
- [ ] **Types that say what an address points at: a logical, and an
      array.** A logical is written as an integer and an array as the
      address of its first element, so a method cannot tell either from
      an integer or from one value, and two procedures of one generic
      name that differ by that alone are not given the name in their
      module's class. Thought of: a structure of one integer for a
      logical, used wherever one is stored, which also tells a host what
      an argument is; and a structure of one element for an array, which
      marks the type of an address and costs nothing as the program
      runs, used only in the methods written under a generic name, since
      anywhere else a host would have to cast at every call. A wrapper
      over managed memory needs neither: it takes a span, a truth value
      or a reference, which C# tells apart already; [*A
      managed layer made from a description*][], has that layer. The name of
      the second is open: an array that brings its description is a
      `FortranArray2D<T>` and the like, so a mark for one that brings
      none wants a name that is not taken for the general case. Close by: choosing in
      the round that finishes what is built in part, the logical with a
      timing beside it since it changes every routine that has one.
- [ ] **Whether a chain of calls that returns to a unit is reported when
      translating.** What a routine called again while it runs meets is
      decided, [*Local buffers: what is not built*][], and
      all but the setting that has it throw is built. Left open there is
      a warning for a chain the translator can prove. Close by: choosing,
      when the setting is built.
- [ ] **The plan says some things in more than one place:** what a
      record costs to read, under input and output, under the
      measurements and under mapped files; the page that cannot be
      touched around the arena and the setting that clears every local,
      which are here too. Close by: each said once
      and pointed at, as its stage of `ROADMAP.md` is taken up.
- [ ] **Where the publishing pipeline runs.** [*Before
      Fortrania is published*][], has what weighs in it. Close by: choosing,
      before the first release.
- [ ] **The release pipeline is not written.** Decided: pushing a tag
      starts it, `v` and the version for everything that follows the
      root `Version.props`, the component's folder name before it
      (`build/v0.3.1`) for a component with a file of its own; it builds
      that commit as a release and publishes to nuget.org, and nothing
      else ever publishes there. It refuses a tag that is not the version
      in the code, a commit that is not on the default branch, and a
      version nuget.org already has. It also makes the release on the
      repository's host and attaches the command to it as a program that
      stands alone, [*What the command does not do yet*][].
      Close by: the workflow, and trusted publishing set up on the
      nuget.org account, before the first release.
- [ ] **What the packages show a caller is reviewed whole before the
      first release without a label.** That release is the first whose
      surface is promised; until it, a public member is changed for
      nothing. Much went internal in the round before the diagnostics
      file, the translator's syntax, analysis and emitting, the
      contexts' constructors, and it was done a part at a time, never
      as one list. Close by: every public type and member of the three
      packages listed, each kept for a caller that can be named, a
      host, a plugin or translated code, and the rest made internal, in
      a change of its own before the label comes off.
- [ ] **Nothing stops a version that was released from being built
      again, until the baseline is set.** `Version.props` holds the next
      release's number and is raised by hand after a release; a ci build
      made before it is raised sorts below the release it follows. A
      number not above `VersionBaseline`, the release the packages are
      validated against, fails the build already, once the baseline is
      written after the first release. Close by: a step of the ci
      pipeline that fails when the version in the code is already on
      nuget.org, once there is a release to compare with.
- [ ] **A build on a developer's machine has no feed.** It is numbered
      `-dev` and packed to whatever folder is named; nothing reads it
      from there. Close by: a folder feed named by an environment
      variable, if testing a change in the repository that uses the
      packages turns out to need one.
- [ ] **Nothing makes a translation clear what it takes from the stack.**
      It is left as the stack had it, as FORTRAN leaves it, and a program
      that reads a local it never set shows that only by a wrong answer.
      Wanted: a setting of the translator's that has every local cleared,
      or filled with a value that stands out, for finding such a program.
      Close by: the setting, and what it writes in place of the class's
      `[SkipLocalsInit]`.
- [ ] **The benchmarks measure code compiled once, without a profile.**
      `tools/benchmarks` turns the runtime's tiered compilation off so that
      a short run measures one thing, and so measures none of what a
      long-running program gains from its own profile, a call compiled
      into its caller above all. Close by: a job that runs with tiering on
      and warms up until the code has settled, in a process of its own,
      for the figures of a change that turns on a call's cost.
- [ ] **A paired figure moves with where the compiled code lies**, as
      `tools/benchmarks/README.md` says. Close by: each
      comparison measured in several processes of its own, the order of
      compiling varied, and the range of their ratios reported in place
      of one. The snapshot of the kernel met the same from the other
      side, the reference compiler's time moving by up to a third from
      one process to the next, and took each figure against the other
      contenders of its process:
      [`docs/design/optimization.md`](docs/design/optimization.md).
- [ ] **That every machine gives a level's bits is checked from outside
      this repository.** A probe kept apart works each product out on
      hosted runners and compares a hash of its bits, run by hand
      against a commit of this repository;
      [`docs/design/optimization.md`](docs/design/optimization.md) has
      what it found. Close by: a workflow of this repository started by
      hand, as the tests on the other byte order are, and run at the
      same checkpoints.
- [ ] **What takes the snapshot of the kernel beside compilers and
      libraries is not in the repository.** The race of 2026-12-20 was
      run by a harness on a developer's machine, with the libraries it
      calls built there, and nothing of those may be kept here. Close
      by: the driver and shims of
      [`docs/planned/benchmarks.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/benchmarks.md), in
      the kernel's repository, taking each library by a
      path it is given and leaving out what is not there, so that
      whoever has them can take the snapshot again. Once the kernel is
      a library of its own, [`ROADMAP.md`](ROADMAP.md), there are two
      races, and each is a standing check of speed and of nearness more
      than a race:
  - **The library against libraries**, called directly: oneMKL,
    OpenBLAS, BLIS, and the reference compiler's own routine, which
    alone keeps the textbook's order and so is what strict arithmetic
    is set against.
  - **The runtime against compilers**, through the whole pipeline: the
    reference compiler and Intel's, each by itself and sent to a
    library.
  - **Sets of shapes, each run by itself**: small, medium, large, and
    the odd ones, thin and lopsided, so that a round of tuning takes
    the set it works on.
  - **On hosted runners, by a workflow started by hand.** Times there
    are compared within one run alone, each contender against the
    others of its process; a run records the processor it drew and is
    set beside runs on the like. Which processor is drawn cannot be
    chosen, vectors of 512 bits among them or not; the narrower ones
    are what is least measured. What each library's terms allow on
    such a runner is to be read first.

- [ ] **The arena of local buffers has nothing around it.** The runtime
      has the arena, `StaticLayoutArena`, with its regions and its copies, and
      translated code keeps its buffers there where a context says. A
      page that cannot be touched at each end of a copy is decided and
      not built: it needs the operating
      system's own calls to protect memory, one way on Windows and
      another elsewhere, which the runtime has none of so far. Close by:
      the two pages, with a platform that has neither call left as it is
      now, and `docs/rules/portability.md` saying so.
- [ ] **A call through an argument takes a whole copy of the arena.**
      Each such call opens a copy as large as the first, every region in
      it,
      113,528 bytes for the reference sources with their test program,
      though the procedure called and what it reaches mostly need a
      small part. Ways to take less, each with more code behind it: a
      copy sized by what the procedure called can reach, which the
      translator knows for one of its own; copies that share one piece
      of memory and start where the chain that led to the call ends,
      which needs that end known when the call is made; or a copy's
      memory given back when the outermost call returns. Close by: the
      bytes a copy really uses measured over the reference sources'
      tests, and one of these taken if they are far below a whole one.
- [ ] **A file's count of units is kept until a host lists the files.**
      Where `Share` is said or the files are synchronized, a `FortranIO`
      counts the units on each file in a table, and takes a file's
      count out only when a host lists `FileEntries` and finds no unit
      on it. A program that opens many files of many names keeps a count
      of some 150 bytes for each, sequence and all, for as long as the
      `FortranIO` lives. Close by: the count taken out when the last unit
      on the file is closed, measured against making it again at the
      next `OPEN` of a file opened over and over.
- [ ] **A file synchronized has one sequence, whatever is written of it.**
      A write to any record has a read of another, at once, made again;
      with another context writing a file in memory without a pause, a
      record of 64 bytes took 466 to 536 ns to read where it took 146
      to 223 not synchronized. A sequence for each part of a file, of
      some kilobytes, which a read looks at only where it reads, would
      keep a read of one record from a write of another. Close by: such
      parts measured against one sequence, alone and while written.
- [ ] **The screen and the keyboard are found outside the rules.** A
      unit a program starts with is the context's own writer or reader,
      or the console's provider the options name, or the one named
      `ConsoleFileProvider`, and nothing otherwise; no rule takes it,
      and where nothing gives it a file it is `FortranFile.NullConsole`.
      A rule that takes the units a program starts with, by which of
      the three each is and by the context's tag, would make the console
      one more thing the policy says. Close by: how a rule says the
      screen or the keyboard, what is left of `ConsoleProvider` and of a
      context's own writers, and the default kept as it is.
- [ ] **A path pattern splits the name at every match.**
      `FortranFilePathPattern.IsMatch` makes an array of a name's
      segments each time it is asked, some 150 bytes an `OPEN` for each
      rule with a `Path` the name is asked of; a context's own
      `FortranIO` that leaves a file to the shared one pays it for every
      such rule of its. Close by: a match over the name as a span, with
      nothing made, measured against what is there.
- [ ] **A heap has no options of its own.** A context and a `FortranIO`
      are given their heap to their constructors, [*A
      constructor of theirs leaves nothing to a default*][], and the one
      heap there is, `FortranHeap.Native`, is made from nothing. Close
      by: a `FortranHeapOptions` a host's settings bind to, as
      `FortranIO` is made from `FortranIOOptions`, with the heaps
      `docs/planned/memory.md` plans, [*A context's native memory comes
      from one heap*][].
- [ ] **Two paths to one file on disk are two files.** `DiskFileProvider`
      tells one file from another by its full path, so a file reached
      by a link, or by two links to one file, is two: an `INQUIRE` of
      one does not find the other open, who else may have the file is
      counted for each alone, each is held in memory by itself, and
      where both are written and written back the last to do so wins.
      Nothing is read that is not the file's. Of two compilers asked
      with a hard link, the reference compiler takes the two for one
      file and Intel's for two, `VARIANCES.md`. Telling them by the
      system's own number for a file is the mend, and is parked for two
      reasons. It costs: on the machine it was measured on, 36 to 43 µs
      to ask, as much as opening the file again, where the path takes
      under one; so it is to be asked once for each path and kept, and
      to be an option of the provider's. And the platform has no call
      for it: it is a native call for each system, with its own layout
      of what comes back, where the runtime has none at all today;
      following a link to its target, which the platform can, takes
      longer still, 53 to 78 µs, and does nothing for two links to one
      file. Close by: the option, the system's number kept by path, on
      each system the runtime is tested on, when a program is met that
      needs it.
- [ ] **A heap cannot be put around a host's own.**
      `DelegatingFortranHeap` is put around a `FortranHeap` and hands on
      its two calls for a bare block, which a heap that is only an
      `IFortranHeap` does not have. Close by: a heap around any
      `IFortranHeap`, which hands on `Rent` and gives a block that tells
      it when it is made longer or given back, with the pool and the
      budget the plan has written over it.
- [ ] **Memory a host holds natively is mounted only as a
      `Memory<byte>`.** `MemoryFileProvider.Mount` takes managed memory,
      or what a `MemoryManager<byte>` of the host's makes of native
      memory. A block of a `FortranHeap`, and an address and a length,
      would be mounted as they are, read where they lie with no call
      through a manager. Close by: which of the two, who frees the
      memory, and a read of a mounted block measured against a
      `Memory<byte>` over the same memory. A file a program makes in the
      provider's heap, in pieces, measured against a mount, beside it.
- [ ] **A snapshot of a disk's file opens the file twice.** Whether one
      that is kept is still the file's is asked of a handle of its own,
      when the file was last written and how long it is, and the
      snapshot is then read through the file the provider gives, which
      says nothing of its handle. Every other provider's file is opened
      once for both, `FortranIO.OpenSnapshot`. A file the provider gives
      saying its handle, where it has one, would let the disk's be opened
      once too; that is a member of `FortranFile`, so it waits for a
      second reason to have one. Close by: the handle said by the disk's
      file, and the snapshot taking the time and length from it.
- [ ] **What a program unit's first use costs is looked at again for a
      library of thousands of units.** A program unit's class makes its
      one instance when a statement of the unit is first reached, which
      took 0.2 to 0.3 ms a unit where it was measured, and 40 bytes of
      heap. For the 141 units of the reference sources that read or
      write that is nothing that shows. [*A class that holds
      its own instance was taken from nine ways to hold what a unit is*][],
      has the ways it was taken from, of which an empty class passed by
      its type costs nothing at first use, and the type as the type
      argument of a method written into its caller is then checked by
      the compiler as the instance is. Close by: counting the units that
      name a unit or a file in the first such library to be translated,
      a numerical library say, measuring a run of it, and changing what
      is passed if the first uses show. How it was measured: a script
      wrote a program of so many units in each form; each form was built
      by itself, beside one with none; and each was run in a process of
      its own several times, for the time and the memory of first use,
      the size of the file, and what a statement costs once compiled.
- [ ] **A method too large for the just-in-time compiler to optimize
      takes a large frame, whatever the setting for local buffers.**
      Eight methods of the reference sources' test program are past the
      size at which that compiler stops optimizing, which leaves them
      slow code and frames of up to 25 KB; the library itself has none
      such. There were nine, with frames of up to 130 KB, before a
      library kept its character constants in one block. Not done
      either: a method reaches another library of its program through a
      property at each call, which is a call where the compiler's
      allowance for writing in line is used up. Close by: parting a
      method past a size into several, and the library taken once into
      a local.
- [ ] **`FEATURES.md` has more to take.** It is written from probes, and
      a row links to the variances of its feature. Left: the tests that
      cover a row, beside its probe; the standards after Fortran 95 row by
      row, where they are listed by their largest features; what
      `docs/planned/language-77.md` lists as not handled yet, as rows; the
      two tables of `VARIANCES.md` that are of another kind, written out
      as its variances are; and what the design says of a statement that
      only does what the language defines, taken out. Close by: each of
      these done, or dropped with its reason.
- [ ] **How long a build and a run of the tests take is to be looked at
      as one round.** Measured on 2026-12-13, with 2,712 tests in the
      largest project: the pipeline builds in 20 seconds and runs them in
      35, a run of it under two minutes in all; a build on a developer's
      machine under Windows took 65 seconds and the same tests 3 minutes
      49. So what is slow is the run at a desk and not the pipeline. To
      find out: where the time goes there, the tests that compile what
      they translate and those that work on files being the first to
      look at; whether the tests of one project can be parted so that a
      change runs the part it touches; and what a document that the tests
      read costs a pull request that changes only it. Close by: the
      measurement of where the time goes, and what is changed for it or
      why nothing is.
- [ ] **What was taken in part is to be finished in one round**, and its
      condition is met: the largest library runs whole, and its own
      test programs give what the reference compiler's build gives.
      Each change of Fortran 90 took what a library at hand wanted and
      refused the rest by name. The refusals are kept once, at the end
      of the design's heading for each feature in
      [`docs/design/language-90.md`](docs/design/language-90.md), *Not
      taken yet* or *Refused by name for now*; what is designed and not
      built is in [`docs/planned/language-90.md`](docs/planned/language-90.md).
      Close by: the round held over a list made then from those, each
      refusal either built or said to stay out with its reason, and
      the entries it answers taken out.
- [ ] **What a context keeps for its units, looked at again: its name and
      how it grows.** What units keep between calls is carved, one piece
      after another, from blocks of 64 KB that are given back with the
      context: an arena as the word is used elsewhere, where here the
      word is kept for the place of local buffers. To weigh in one
      sitting, with nothing to mend meanwhile: whether the documents
      say so, or the thing gets a name that does; and whether 64 KB is
      the size to take at a time, or more is taken at once, the
      translator knowing what every unit of a library keeps. Close by:
      a measurement of what a program of the reference sources holds
      and how many blocks it took, and the choice made from it.

[*A class that holds its own instance was taken from nine ways to hold what a unit is*]: docs/design/input-output.md#a-class-that-holds-its-own-instance-was-taken-from-nine-ways-to-hold-what-a-unit-is
[*A constructor of theirs leaves nothing to a default*]: docs/design/runtime.md#a-constructor-of-theirs-leaves-nothing-to-a-default

[*A managed layer made from a description*]: docs/planned/product.md#a-managed-layer-made-from-a-description
[*Before Fortrania is published*]: docs/planned/product.md#before-fortrania-is-published
[*Local buffers: what is not built*]: docs/planned/memory.md#local-buffers-what-is-not-built
[*What the command does not do yet*]: docs/planned/tooling.md#what-the-command-does-not-do-yet
[*A context's native memory comes from one heap*]: docs/planned/memory.md#a-contexts-native-memory-comes-from-one-heap
