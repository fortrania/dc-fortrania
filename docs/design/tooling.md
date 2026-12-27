# The command, the build and the tools

What runs a translation and what checks it: the command, the build package,
versions and pipelines, and the tools. One of the parts of the design, which
[`DESIGN.md`](../../DESIGN.md) lists.

## The validation suite of the language prints what the reference compiler's builds print

The reference sources do not use all of FORTRAN 77, and their tests
cannot show that the rest is translated rightly. What does is a suite
made to test a compiler of the language, and a tool that runs it both
ways.

### `tools/conformance` sets a translation against the reference compiler

Its `suite` command translates every program of a folder as one library,
with the command, as a user would; builds it; builds each program with the
reference compiler too; runs both, each in a folder of its own with the
program's data on the keyboard; and compares what they print line for line,
and what they end with. It is started by hand, on a developer's machine
or on the host's by `.github/workflows/conformance.yml`: it takes minutes,
and the pipeline that builds every change is to stay quick.

**The suite is the validation suite of FORTRAN 77 of the United States'
standards institute**, version 2.1: 192 programs that test a compiler
statement by statement and say of each test whether it passed, and nine
files of data. Translated as one library, 271 program units, every
program prints what the reference compiler's build of it prints, 10,464
lines, and ends with the same status. Four of the suite's tests fail
under the reference compiler, in three programs, and the same four fail
here.

**It is kept in a repository of its own**, `nist-fcvs21` of this
organization, byte for byte as the institute published it, so that it
can be fetched alone and is nothing of this repository's. That
repository has where it is from, the institute's statement on its use,
and a script that sets the copy against the archive it came from.

- **Forty of its programs no compiler takes as they were archived**, a
  line `PROGRAM` having been put before a program that has its own. The
  two lines put before are taken off by a patch of this repository,
  `tools/conformance/patches/nist-fcvs21`, as a corpus's tests are
  patched: `tools/conformance/suite.sh` copies a checkout, applies the
  patches to the copy and gives it to the tool.
- **The patch holds lines of the suite and none of ours**, and is the
  institute's work as they are; `NOTICE` says so.
- **It was kept with the tool at first**, with the forty altered. A
  copy of the suite as published with the patch applied is that copy,
  byte for byte, which was shown before it was taken out.

**A construct is tested as it is built**, by a small program of this
repository's own in the emitter's tests, with what the reference
compiler's build of it printed beside it. Running those needs no
FORTRAN compiler; writing one does.

## A corpus of real programs is run on the host's machines

Tests written for the translator say what it was meant to do; programs
written by others, for a compiler, say what it is asked to do. A corpus of
such programs is taken through the whole chain, each test translated,
built and run, and what it writes set against what the reference
compiler's build of it writes on the same machine.

- **The corpus is a repository of its own**, `fortrania/burkardt-fortran`
  the first: programs under a licence that lets them be copied, each
  file as its author published it. Nothing of it is in this repository
  but the names of the tests that are tagged.
- **It runs on the host's machines and is started by hand**,
  `.github/workflows/corpus.yml`: the tests are dealt to eight machines,
  so that the whole takes minutes, and never run for a change. A
  developer's machine runs a handful of tests to look at one, with the
  same scripts.
- **The scripts are in `tools/corpus`**, and their headings say what each
  does: `one.sh` takes one test through the chain and says how far it
  came, `all.sh` takes a part of them, `link.pl` gives both compilers the
  test and what it reaches of its libraries, as a linker would, and
  `summary.pl` writes the run's page.
- **A test comes to a stage**: `same`, where the translation writes what
  the reference's program writes, the lines with the date and the time
  apart; or how far it came, `differs`, `run`, `build`, `translate`, and
  `ref`, `link` or `patch` where the fault is on the other side.
- **A program that does not write the same twice is told from the
  others**: the reference's program is run twice. Where its two runs
  differ, a program that seeds its random numbers from the clock or
  prints how long it took, the test comes to `alike` and not to `same`:
  every line the reference wrote the same both times the translation
  has to write so too, and every other has to be of the same shape, the
  same words with numbers in the same places. `unstable` is the test
  whose two reference runs cannot be set beside each other at all. A
  line that gives a time of day is in no comparison.
- **A test that prints what it measured is tagged `times`**: a time may
  come out the same twice and be another the third time, so such a test
  is compared by the shape of its lines whether the reference repeated
  itself or not.
- **What a run needs of a program and its author did not write is a
  patch here**, `tools/corpus/patches`, a folder for a corpus: a unified
  diff for a test, with its reason in its first lines, applied to a copy
  of the test and its libraries before either compiler sees them. The
  corpus is a faithful copy and stays one; a patch that no longer fits
  is the stage `patch`, and a test's line says which were applied.
- **The first patches put a seed**: a program that draws random numbers
  and never puts a seed starts from the system's entropy under the
  reference compiler as in the translation, and no two runs agree. The
  runtime gives the reference compiler's numbers for the same seed, so
  with one put the test writes the same under both, and is a test of
  that too. `make-seed-patches.pl` writes them, two lines before the
  program's first statement, and they are kept as it wrote them. One
  more, made by hand, takes out of a library the call that seeds anew
  from the system and so undoes the seed.
- **The patches are under the MIT license, and not this repository's**:
  it is the license of the files they change, a few lines of which a
  patch shows around what it changes, so that a file with a patch
  applied is under one license and whoever has the corpus may use the
  patches with it. `tools/corpus/patches/LICENSE` has the text, each
  patch says so in its first lines, and `NOTICE` names the folder.
  Decided with the owner on 2026-12-28.
- **A fault of a program that is to be mended belongs with the
  corrections the corpus takes**, and a patch carries it only until it
  is there.
- **A test that is faulty is mended by a patch where it is worth it,
  and left out where it is not.** A patch is made where the test tells
  something, the corpus is one whose source is kept and whose license
  allows the change, and the fault is plain: one test prints a value
  before setting it, and its library asks one question with the wrong
  coordinate, which left a result as the memory was; with two patches
  it writes what the reference writes, two thousand lines. A test is
  left out, by the tag `skip` with why, where the fault is not ours to
  mend, as one that links a library the corpus has not.
- **Two sets, by tags**: `quick` is every test no tag keeps out, `full`
  has those tagged `slow` too. A test tagged `skip` or `needs-input` is
  in neither, with why beside it. A test with two tags has two lines,
  as one that is slow and prints the times it measured. The tags are a
  file here, named for the corpus; the run's page lists the tests of
  which the reference's program or the translation took five seconds or
  more, which is where `slow` comes from: a test whose reference takes
  eight or more.
- **A program may run three minutes**, three times what the slowest
  reference takes on the host's machines, which at one minute it ran
  past in one run of two.
- **The reference's builds are not optimized.** With `-O2` and no
  contraction of a product and a sum, a run of the full set had three
  tests differ that are the same without, each in digits at the edge of
  the precision, and the slowest test's reference took 47 seconds where
  it took 60: too little gained for what is lost. The pipeline takes
  more options for the reference compiler when it is started, which is
  how this was measured and how it is measured again.
- **The translation runs with strict arithmetic**, the plain loop's
  bits, since that is what the reference compiler's build computes.
- **Trade-off taken**: the scripts are of the shell and Perl, which the
  host's machines have, and not a program of the solution: they were a
  developer's own first, and a program is owed when a second corpus
  wants what they cannot do.

## The command is `fortrania`, and its first word what to do

`Fortrania.Cli` is a .NET tool whose command is
`fortrania`, and `fortrania translate csharp` translates to C# the project
settings files make.
It is a thin program over `Translator.Run` and holds no rule of a
translation's own. The package is named for what it is beside the
translator's, a command line; *tool* is a word of this repository's
layout already, for what is never published.

    fortrania translate csharp --name <project> [settings]... [--summary <file>]
                               [--reference <assembly or summary>]... [--plugin <assembly>]...
                               [--force] [--fetch never|once|always] [--inventory <file>]
                               [--diagnostics <file>] [--namespace <namespace>]
                               [--scaffold [--entry <program>] [--framework <framework>]]
    fortrania show diagnostics <file>
    fortrania --version

- **A run is one project, and its name is always given.** `--name` is the
  project's, its assembly's, and is never guessed: a build passes its
  assembly's, and nothing else is the same wherever the project is
  compiled. A project translated against another names the other by
  `--reference`, an assembly or a summary file.
- **Each settings file is named, or those of a folder taken.** Named as a
  folder, or not at all, the command takes every `fortrania.json` and
  `*.fortrania.json` in that folder or the one it is run in, and refuses
  none. It looks in no folder above, so that no file is taken that nobody
  pointed at. Its paths are taken from where it lies, as
  `Translator.Run`'s are, so a translation is the same from whatever folder
  it is started. All of them are the one project.
- **What the project is, is the command's to say**, for a translation
  made from the command line alone: `--scaffold` writes the project around
  it, with `--entry` and `--framework` for what it writes, `--namespace`
  gives its classes another namespace, and `--summary` keeps its summary
  elsewhere than beside the first settings file. `--entry` and
  `--framework` without `--scaffold` are refused, since they would do
  nothing.
- **`--fetch` says when the sources are downloaded, as the translation
  runs**, those the settings say where to download from. `once`, the
  default, downloads a folder that is not there and never again once it
  is. `never` reaches no server: a project whose sources are not on the
  machine is compiled as it was translated last, read from its summary,
  where that is all there, and one with neither fails and says to fetch.
  `always` downloads on every run and replaces the folder, but only one a
  fetch made, which holds the file `.fortrania-fetched` saying what from: a
  folder without it is somebody's own, and is refused and left as it is.
  The new folder is checked and expanded beside the old, which is moved
  aside and back again where the new cannot take its place, so a download
  that fails leaves the sources as they were. Two fetches of the same
  sources at once, as two projects of one build may make, each download
  to a folder of their own, and the one that finishes second takes the
  first's folder. Fetching is not a command of its own: a translation
  fetches what it reads, and no pipeline has yet wanted the one without
  the other.
- **`--inventory` is for a build**: a list of what the run read and what
  its translation is made of, by which the build tells when to translate
  again and what to compile; *A project translates its FORTRAN as it
  builds* has it. It holds every path in full, so it is the build's own
  and lies in its intermediate folder, where the summary, which is
  embedded and committed, holds none.
- **`--diagnostics` writes what the run reported to a file**, in SARIF, the
  format the tools around a build read: the C# compiler writes it, an
  editor shows it against the source, and a host of repositories shows
  it on the lines of a pull request. A format of our own would be
  smaller and was not taken, since nothing would read it. The lines the
  command prints are as they were; the file is beside them, for what
  comes after the run.
  - **Every error and warning is a result**, with its level, its file
    and its line. A message has no rule yet, the messages having no
    codes; the file holds a result without one as readily as with one.
  - **What the run found that is no warning is a note of its own
    rule:** a call that passes one storage as two arguments,
    `aliased-arguments`; a variable off its type's alignment,
    `unaligned-variable`; a call that passes a 4-byte number where 8
    bytes are read, `widened-argument`. Only the translator's caller
    could ask for these before. A call that is warned of besides is
    said once, as the warning.
  - **What is in it is what someone is to look at:** a list that is
    empty means there is nothing to. So how much of the stack each
    procedure takes is not there, being a row for every procedure
    whether or not anything is the matter; a chain that takes more than
    a limit would be.
  - **It is written whether the translation was done or not**, a
    failed one having its errors there, and holds every path in full,
    so it is the build's own and lies in its intermediate folder as the
    inventory does. A program that translates through `Translator`
    writes one with `TranslationDiagnostics.Write`, and reads its
    errors and warnings back with `ReadMessages`.
- **The first word is what to do, and the second what to translate to.**
  Another thing to do is a word beside `translate`, as `show` is, and
  another target a word beside `csharp`, each
  with options of its own. `translate` is the repository's own word for
  the job, its translator and its translations; `transpile` would say it
  compiles, which it does not. `csharp` is spelled out as other tools
  spell it, and `cs` stays at hand as a shortening.
- **A word or an option may be shortened at a prompt** to any start of
  it that no other shares, as the consoles of network switches and
  `diskpart` take one: `fortrania t cs --name Example --fo`. A word given
  in full is always that word, `--name` beside `--namespace` among them;
  a start that several share is refused with each of them named. Since a
  word added later may share a start, a script, a build file and the
  build package spell every word in full. No library was taken for it:
  the common ones for .NET have no such matching, and the rule is a few
  lines.
- **Not a name made of the target**, as `f2c` and `f2j` are: that needs
  a name for each, and the obvious ones are not all free, `f2fs` being a
  file system and `f2` alone a tool that renames files. The short names
  stay where they clash with nothing: the repository carries `f2cs` and
  `f2csharp` among its topics on its host.
- **One command, and no second name for it.** A tool package gives one
  command, so a short name would be a second package to publish and to
  keep in step, for what a start of each word already does at a prompt.
  A program standing alone is named `fortrania` too.
- **Messages go to the error stream** in the form a build reads, a file
  and its line, and the outcome to the output. It exits with zero when
  it did as asked, one when the settings or the translation failed, and
  two for a command line it does not take.

## A project translates its FORTRAN as it builds

`Fortrania.Build` is a package of build targets: a project
that references it translates its own FORTRAN before it compiles, the way
a project compiles `.proto` files, and comes after the projects it
references, so that a build of a solution, of one project or of several
finds everything in order. It is built in `libraries/core` with the
translator and the runtime, so that the three keep one version, and is a
development dependency, which a package of the project does not pass on.

- **A project's settings files are items of their own**, `Fortrania`, as
  its `.proto` files are `Protobuf` items: every `fortrania.json` and
  `*.fortrania.json` in its folder, which a project may take out or add
  to the usual way, `<Fortrania Remove="old.fortrania.json" />`, or turn
  off with `EnableDefaultFortraniaItems`. They are picked up by default,
  where protobuf's are not, since a settings file beside a project is
  there to be translated, where a `.proto` is often another's to import.
  They are no longer `None` items, and an editor offers `Fortrania` as
  what a file is for. The package's props add them, so that they are
  there before the project's own items.
- **The project is named for its assembly.** The build passes
  `$(AssemblyName)` as the translation's name, and all its settings files
  are the one translation; the project file is the project's own, and the
  build never scaffolds.
- **References are what the project references.** The build passes the
  translator the assemblies its project and package references resolve
  to, the framework's left out, and the translator reads the summary each
  translated one carries; `translation.md`, [*A project is translated
  apart by the summaries of those it calls into*][], under *A summary
  comes in an assembly or as a file*, has it. MSBuild is the one place
  references are said, and a program that has a translated library only
  as a package is translated against it rightly.
- **The summary is kept beside the project file and embedded**, as
  `<assembly>.fortrania-summary.json` and `Fortrania.Summary.json`, for a
  project that references this one, and a copy is put beside the assembly
  for that project's build to watch.
- **Whether a translation is kept is where it lands.** In the project's
  folder the SDK compiles it as any file there, and the build adds only
  what it wrote there for the first time, which the SDK did not see when
  it listed the folder; whether it is committed is the repository's
  `.gitignore`'s to say. Anywhere else the build adds the whole
  translation to the compilation. The variable `$(IntermediateOutput)` is
  the build's intermediate folder, so that `"output":
  "$(IntermediateOutput)/fortrania"` lies under `obj/`, per project and
  per configuration, and goes with `dotnet clean`; the command, which has
  no such folder, says the variable has no value. A clean removes only
  what lies in that folder, so a translation kept in the project's folder
  stays, and so does the summary.
- **`FortraniaTranslate`**, `never`, `ifChanged` or `always`, is for one
  build, and for the whole project, since its settings files are one
  translation. `never` runs nothing: no settings read, no sources, no
  download. The SDK compiles what the project's folder holds, what a
  translation in the intermediate folder left is compiled as the last
  inventory lists it, and the summary beside the project file is
  embedded; a project told never that has no summary is refused, since
  nothing could call into it. It is protobuf's `ProtoCompile="false"`,
  for a project and not a file. `always` writes every file again. Empty or
  `ifChanged`, the project is translated when what it was made from
  changed.

### The step runs only when its outcome could differ

A translation that changes nothing still reads and analyses every unit,
eighteen seconds for the toolkit's library, so the build does not ask the
translator. The command writes an inventory of each run, `--inventory`, as
`obj/fortrania.inventory`: every file it read, the file patterns its sources
name, the files those matched that the settings ignore, and every file the
translation is made of. The build runs the step when one of those it read is
newer than the inventory, when a file that is not ignored comes to match a
pattern or one read or made is gone, when the command line changes, a new
version of the package or other settings or references among it, or when the
copy of a referenced project's summary changes, which it does only when the
summary does, so that a library compiled again for any other reason
translates nothing that calls into it. A variable's value taken from the
environment is not watched; a build told `always` translates whatever is
there.

### A build that does not translate says the last run's warnings again

A warning of a translation was seen by the build that translated and by no
later one, since on those nothing ran to say it, though what it is about was
still in the source. The step has the command write what it reports to a
file, `--diagnostics`, as `obj/<assembly>.fortrania-diagnostics.sarif`, and
where it finds nothing to translate it has the command say the file's errors
and warnings again, `fortrania show diagnostics`, as the lines a build reads
for them. So a warning stays on every build until what it is about is
mended.

- **The command reads the file, and not the build.** A build's own
  language has no reader of JSON, and a task of the package's would be
  an assembly loaded into the build; the command is run already, and
  says a line as it did the first time, so a build shows the two alike.
- **What ran is told by what the run gave**, its exit code, which is set
  only where the command ran: a step that is skipped as up to date
  gives nothing, and that is when the file is said again.
- **The option is a noun and the command a verb.** The option was
  `--report` when it was first built, a word that is both, which reads
  as an instruction to report; the rules for a command line ask a word
  that is not, as `--inventory` is. `show diagnostics` has the verb
  first and what is shown after it, as `translate csharp` has, with
  room for another thing to show. The class that writes and reads the
  file is `TranslationDiagnostics`, one word for the one thing.

### Sources are fetched as the translation runs, once unless told otherwise

A package's targets are imported once restore has run, so its first restore,
on a clean machine, cannot fetch anything; the step fetches instead, as it
translates, and only when it is to translate. It passes `FortraniaFetch` to
the command as `--fetch`: `once` unless set, `never` for a machine that is
never to reach a server, where a project whose sources are not there is
compiled as it was translated last, and `always` to download again on every
translation. The policy is left out of the command line the build compares,
since how the sources come is not what they are translated to.

**The targets run the command as a program of its own**, carried in the
package under `tools/`, with the `dotnet` the build runs on, and load
nothing into the build: Visual Studio and `dotnet build` load build tasks
into different runtimes, and a separate program is the same one for both.
The translator knows nothing of MSBuild. A source generator is not the
way either: one runs inside the editor as the user types, and is not meant
to read thousands of files and write a hundred thousand lines. Its
messages, in the form a build reads, are the build's errors and warnings.

## A package's version is in the code, and the build says what kind it is

`Version.props` holds one number, major, minor and patch, and it is the
next release's. Every package built beneath the file takes it, so the
translator and the runtime always carry the same one, which is how a user
knows which runtime a translation runs on. A component that is versioned
apart carries a file of its own, found first; none does yet.

What follows the number is not written anywhere. A build is one of four
kinds, and says which: one that is published nowhere, on a developer's
machine or for a pull request, `0.1.0-dev`; the
pipeline's build of the default branch, `0.1.0-ci.42`, with the pipeline's
own counter; a release with a label, `0.1.0-preview.3` or `0.1.0-rc.1`,
the label set in `Version.props` and the counter of the release after
it; and a release,
`0.1.0` and nothing after it. So no commit exists
only to change a version for a build, and a version cannot be told what it
is not: a package without a label was built as a release. The counter
stands after a dot, where it is compared as a number.

### Two registries, and each takes one kind

The pipeline's builds go to the package registry the host keeps beside the
repository, which only those with access read, and the oldest are removed
there as new ones arrive, since they are of no use once a few newer exist
and the space is limited. Releases go to nuget.org and nothing else does: a
version there is permanent, and whoever reads it should be able to take it
for finished.

### A pipeline for each kind, and they share their steps

`dev` runs for a pull request: it restores from the lock files, builds and
runs the unit tests, and has nothing that publishes, so nothing a pull
request starts can reach a registry. `ci` runs for the default branch: the
same steps, then it packs, and *Deploy* publishes exactly the packages that
run tested. The steps are written once and both call them. Each names what
it is started by: `dev` everything a build reads, `ci` what a package is
built from, so a change to the tools or to tests alone is built and tested
as a pull request and publishes nothing when it is merged. Neither is given
a secret: the registry beside the repository takes the run's own token,
which may write this repository's packages and is gone when the run ends.

### A package has a page of its own

`PACKAGE.md` beside a project file is packed as the package's `README.md`,
which is what a registry shows of it. It is written for someone who has only
the package: what it is, the few lines that use it, what it does not do yet,
and whole addresses for the rest. The component's `README.md` is for someone
in the repository, with links that hold only there, and is not packed. A
change to a `PACKAGE.md` alone starts the pipeline that publishes, as no
other document does, since it changes what a package holds.

[*A project is translated apart by the summaries of those it calls into*]: translation.md#a-project-is-translated-apart-by-the-summaries-of-those-it-calls-into
