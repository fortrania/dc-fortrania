# What is translated, and how it is said

How a translation is described and what it is made of: settings files,
sources, a routine for each platform, projects and plugins. One of the parts
of the design, which [`DESIGN.md`](../../DESIGN.md) lists.

## A translation keeps the terms of its sources

The translator and the runtime are under the Apache License 2.0, and
nothing here is translated from anybody else's sources. What a user
translates is a derived work of what they translated and stays under its
terms, which the translator cannot know: a translated file's header names
the unit and the file it came from and claims nothing more, and the
comments of the source, a notice of its own among them, are carried into
it. A project that publishes a translation says what its terms are.

## A project is translated apart by the summaries of those it calls into

What a unit shows another is its summary, `analysis.md`, [*What crosses
program units is a summary, not a tree*][]; what a project shows another
is the same, gathered. Each project a run translates writes
`<name>.fortrania-summary.json` beside its project file: for each of its
sources the class it became, and for each procedure its interface, what
it does with each argument, how deep a call of it can go and how deep
beneath it a procedure it was passed can be called; each of its modules,
with what a `USE` of it brings in; and the project's
working region, its own bytes and what a call into it can reach. Its
assembly carries it, and a project that calls into it is translated
against it, reading none of its sources.

- **The summary is part of what is built, so it is kept with the
  source.** It lies beside the project file and is committed with it, as
  `packages.lock.json` is; a diff of it says when what callers see has
  changed, and a checkout whose translation is committed can be built
  without translating, its summary there to embed. A run may keep it
  elsewhere, `TranslationProject.Summary` or the command's `--summary`.
- **What each argument is used for is the effect, not the uses.** A unit's
  summary says what its own statements do with an argument and where they
  pass it on; a caller in another project cannot follow where it is
  passed, since it reads none of the project's sources. So the summary
  carries the answer `ArgumentEffects` works out over the whole project,
  the projects it calls into counted too, and where each argument is
  passed is left out.
- **Translated one project at a time, a translation gives the same files
  as all at once**, byte for byte. Verified on the reference sources: the
  test program translated against the main library's summary, with the
  toolkit's sources gone, gave the same 593 files and the same stack use
  as the two translated together, in 44 seconds where the two take 2
  minutes 46.
- **A procedure to a line.** The toolkit's summary is some 2,000 lines and
  1.1 MB, and is read in a diff as well; the same text is written for the
  same project, so a translation that changes nothing a caller sees
  rewrites nothing.
- **A summary comes in an assembly or as a file.** A reference the options
  name, `TranslationRunOptions.References` or the command's `--reference`, is
  an assembly, read for its resource `Fortrania.Summary.json` without
  being loaded, or a summary file, for a project not built yet; the
  project it holds takes part as one read from its summary does. One that
  an assembly brings has no folder here, and whoever passed the assembly
  refers to it; one a summary file brings is referred to by a project
  file beside the file, where there is one. An assembly without the
  resource is passed over. Two references defining one procedure are
  refused, since a call could not tell which it reaches, and so is one
  holding a project of the run.
- **Told never to fetch, a project whose sources are not here is compiled
  as it was translated last**, read from its summary, where what it wrote is all
  there: the summary, and each manifest with every file it lists. The
  summary alone is not that, since it is committed where the translation
  may not be.

## What is translated is set out in settings files, and the project is its own

A settings file describes FORTRAN to translate: its sources, how they are
translated and where to. The paths in it are taken from where it lies. It
is JSON that may hold `//` and `/* */` comments and trailing commas, as
.NET's own `appsettings.json` may, because a file a person edits needs the
reason beside the setting; standard JSON has neither, and a strict reader
elsewhere refuses such a file.

    {
      "output": "$(IntermediateOutput)/fortrania",
      "sources": [
        { "name": "TestUtil", "files": [ { "paths": [ "testutil/*.f" ] } ] },
        { "name": "TSpiceMain", "files": [ { "paths": [ "tspice/*.f", "tspice/*.pgm" ] } ] }
      ]
    }

- **What changes the code that is written has a group of its own,
  `emit`.** A setting that says neither what is translated nor where,
  but which of two ways the same program is written, is under it, so
  that the root of a file is its sources and its folders and nothing a
  reader has to tell from them:

      "emit": { "textConstantPooling": "disabled", "arrayLoopOptimization": "disabled" }

  **A key there names what the translator does or what the sources may
  do, and its value is a word.** What is switched on or off is `enabled`
  or `disabled`; none is `true` or `false`, so one that comes to have a
  third answer keeps its key, and one that is a number says what it
  counts. The answer of a file that gives none is the first, and for
  these five it is the fastest:

  | Key | Answers | The first gives | The other gives |
  |---|---|---|---|
  | `textConstantPooling` | `enabled`, `disabled` | a method with hundreds of constants that stays fast, and its frame small | each constant where it is used, as the FORTRAN reads |
  | `formatPooling` | `enabled`, `disabled` | a format of the source read once for its library, and nothing looked for at a statement | each statement giving its format as text, as the FORTRAN reads |
  | `namedConstantInlining` | `enabled`, `disabled` | a complex or text constant written where it is used, with its name beside it as a note | one brought in from a module reached through the module's member, which an editor finds every use of |
  | `arrayLoopOptimization` | `enabled`, `disabled` | a long copy, fill or search done by the runtime, several times as fast | the loop alone, some lines shorter |
  | `argumentAliasing` | `forbidden`, `allowed` | scalar arguments kept in locals, faster wherever one is used in a loop | sources that pass one storage as two arguments, which FORTRAN 77 forbids, run as they were written |

  Each is said where it shapes the code, and a remark the translator
  writes beside what one of them would change names the key and the
  answer under its group. A setting that is not for speed says so in
  its row when it joins them.
- **In code the file is `TranslationOptions`, and what one run is told
  `TranslationRunOptions`.** The words of the documents stay: a
  settings file holds settings. The classes are named as the platform
  names what a component is given, options, and a part of the file is
  nested in the class of the whole, `TranslationOptions.SourceOptions`,
  `FileOptions`, `VariableOptions`, `LocalOptions` and `EmitOptions`, so
  that one file has every setting with its default and its reason, and
  a name of one of them meets no other of the platform's. The file's
  class has the plain name, being what a plugin and a host read; the
  run's is met by whoever calls `Translator.Run`, the command above all,
  and is named for that call. What the run says of the runtime it
  compiles against is its own part, `TranslationRunOptions.RuntimeOptions`.
- **The project is what compiles them, and says the rest.** A project,
  `TranslationProject`, is an assembly: its name, which is the assembly's,
  the settings files it is made of, and where its summary is kept. Its
  name is what other projects know it by when they are translated, the
  name of its summary, and its namespace where nothing else gives one;
  at run time a context knows it by the object its libraries give, and
  translated code writes no name of it; it is never taken from the
  settings, since every settings file of the project would have to say
  the same, and a build gives it as it gives the assembly its name. What
  the assembly is besides, its framework, how it refers to the runtime,
  whether it is an executable, is its project file's, as a project says it
  of the `.proto` files it compiles. Settings of a project once stood in
  the file, and were read only to write a project file the first time,
  after which they said nothing.
- **The settings files of a project are one translation.** Their sources
  call each other freely, in both directions, and share one region of
  local buffers, laid out over all of their procedures: a project of
  two files that never call each other needs as much as the larger, not
  both. So a project is translated whole or not at all; there is no
  freezing one of its files and translating another, which would move the
  region under the frozen file's code.
- **A run translates one project or several.** `Translator.Run` takes one
  or several, and those of one run call into each other: one translated
  with those it calls into is translated as it is against their
  summaries, above. Nothing is inherited from another file, so two that
  read one download each say where it is.
- **Each source is a class.** A source is one FORTRAN library: its files,
  always given as a list, and a name that is its class. Two libraries of
  one project stay two classes, so that a library's class is the same
  however it is packaged and two libraries may each have a routine of one
  name. A settings file may give its classes a namespace of their own; the
  project's name is the default.
- **A class may not have the name of a part of its namespace**, which C#
  allows and every use of the name then trips over. The translator refuses
  it and asks for a class name; it does not rename by itself, since the
  class would then not have the name that was written.
- **`output` says where a settings file's sources are written, and has no
  default**, so that nothing is written to a folder nobody named; `"."`
  is the settings file's own. Every relative path is taken from where the
  settings file lies, so that projects whose settings lie apart refer to
  each other from where each is. Two settings files of a run may not be
  written to one folder, where each keeps a manifest of its own.
  Translated sources go to a folder of their own there, a folder per
  source, and a new translation removes there only files that say they
  were generated. The classes are partial, so hand-written files beside
  them add to the same classes.
- **When to translate is not the settings' to say.** A file is translated
  when the project is; whether the project is, its build says, as protobuf
  leaves a file out of generation by an item's metadata and not by the
  file; `tooling.md`, [*A project translates its FORTRAN as it
  builds*][], has how.
- **References between projects follow from the calls**, since the
  translator knows which source defines every routine called; there is
  nothing to say of them. Projects that call each other in a circle are
  refused, since their regions are laid out one after another; sources of
  one project may call each other freely.
- **All of it or none.** The settings are checked, every source read and
  checked, and every unit emitted before the first file is written, so an
  error anywhere leaves what is on disk as it was. A file whose text is
  already what it should be is not written again, and a build that looks
  at dates sees no change.

### A source's files are what its paths find, less what it ignores

Each entry of `files` is an object, its `paths` and `ignores`, and the
platform it is for where there is one, below:

    { "paths": [ "$(Toolkit)/src/**/*.f" ],
      "ignores": [ "**/test_*.f", "regex:^spicelib/zz.*\\.f$" ] }

- **One shape.** A list is a JSON array, never a string with a separator in
  it: a separator such as `;` may be part of a file's name on every
  system, and an array keeps a comment beside each item. A bare string for
  an entry would be a second way to say the same thing.
- **A path is a glob.** Any part may have `*` and `?`, and a part that is
  `**` stands for any number of folders, none among them; as the last
  part, for every file beneath. The folder before the first part with a
  wildcard is the path's root. A name is compared as the file system
  compares it, and a folder a link leads to is not followed beneath `**`,
  which could lead in a circle.
- **An ignore filters what the paths found, and wins.** It is a glob, or
  a regular expression after `regex:` (`glob:` may say the first). It is
  matched against a file's path from the root of the path that found it,
  parts joined by `/`: not the full path, which holds the machine's own
  folders, nor one from the settings file, from which a variable may lead
  anywhere. Both kinds ignore case, so that one settings file ignores the
  same files everywhere. A glob matches the whole of that path, so
  `**/test_*.f` is a name at any depth; a regular expression matches
  anywhere in it unless anchored, as `Regex.IsMatch` does, and runs
  without backtracking, so that none can take time without end. A path
  whose every file is ignored found what it names; one that finds nothing
  is an error.
- **A regular expression only filters.** Finding files needs a folder to
  list, which a glob says and a regular expression does not, so `paths` are
  globs alone. The prefix is the one Mercurial's patterns take, `re:`
  written out: `:` stands in no file's name on Windows but after a drive.
- **A build watches the paths, and is told what was ignored.** A file that
  comes to match a path is a change, and the build translates again. One
  the settings ignore is written to the inventory as ignored, so that its
  being there is no change; a new one is, once, until the inventory says
  so.

### A source says which project a module of one name in several is taken from

Two projects may each have a module of one name, which a project that uses
both means by one `USE`. Where the sources do not settle it, `imports`
does, on a source and on an entry of its files, by the module's name and
the project's:

    { "name": "Orbits",
      "imports": { "UNITS": "Example.Geometry" },
      "files": [
        { "paths": [ "src/*.f90" ] },
        { "paths": [ "src/galactic/*.f90" ], "imports": { "UNITS": "Example.Astro" } } ] }

- **A unit takes the module of its own project**, whatever this says; then
  the one its file's entry imports, then the one its source does, then the
  only one there is. A file one of them includes is read with its imports.
- **With two and nothing said, a `USE` takes both as one**: a name only one
  has comes from it, and one both have is refused where the unit names it,
  with both projects in the message and this setting. Two modules of one
  name that both have a procedure of one name are refused whatever is
  said, since a call could not tell them apart.
- **A name is compared without regard to case**, as the language compares
  it. One that imports from a project the run does not have, or from one
  that has no module of the name, is refused: the setting would otherwise
  do nothing that anyone would see.
- **It is named `imports`, as one language or another names bringing in
  what another unit has**, and not `use`: it is for a name of the program
  that more than one project has, of which a module is the first.
- **Why two modules of one name are taken at all, and how the reference
  compiler's tools meet the same case**, is
  [`module-of-one-name-in-two-projects`](../../VARIANCES.md#module-of-one-name-in-two-projects).

### A source may take a routine from another platform's copy, and its library chooses which runs

FORTRAN that runs on several platforms often comes as a copy for each, alike
but for a few routines. An entry of a source's `files` that says a platform
names files that stand in for the source's own on it:

    { "name": "Core", "files": [
        { "paths": [ "linux/*.f" ] },
        { "paths": [ "windows/zzplatfm.f" ], "osPlatform": "windows" } ] }

- **Each unit of a platform's files is a variant of the unit of its name**
  among the source's own, those of the entries that say no platform, the
  base, which runs wherever no variant does. A source has to have files
  of its own; a variant with no base is refused, and so is one that is not
  called as its base is: the same procedures, the same arguments, the same
  C# signature, since callers are written against the base.
- **The platform is .NET's: `osPlatform`, `processArchitecture`, or
  both.** A system is named as `OperatingSystem.IsOSPlatform` names it,
  `windows`, `linux`, `macos`, and is not checked, since .NET's set is open:
  a name it does not know runs where a context is told it is on that
  system and nowhere else. An architecture is a member of .NET's
  `Architecture`, a closed set, so any other is an error. Of the variants
  that suit a platform, the one that gives both is chosen first, then one
  that gives the system, then the architecture; among equals, the first
  given.
- **One class still, and the choice is made once.** The unit is written
  for each platform under names derived from its own, `_ZZPLATFM_windows`
  and `_ZZPLATFM_base` in `ZZPLATFM.windows.g.cs` and `ZZPLATFM.base.g.cs`,
  each with its own saved state, and `ZZPLATFM.g.cs` holds a method of
  the procedure's own name that calls the one chosen. The library's
  constructor chooses, from its context, into a field that is zero for the
  base; a call costs that field's test and is compiled into its callers.
  One package serves every platform, which a choice made when the
  translation is compiled would not.
- **The context says which platform it is on.** `FortranContext.IsOSPlatform`
  answers from the machine, or from `FortranContextOptions.OSPlatform`
  where a host gives one: a host on Linux can run what was translated for
  Windows, to test it above all. A given system is matched by its name
  alone, without regard to case, `macos` and `osx` being one as they are
  to .NET; no other name is taken for another, so as not to close the set.
  A record written as text ends as that system's lines do unless
  `NewLine` says otherwise, so what the program writes and what a variant
  expects of its files agree. The architecture is the process's and
  cannot be given: a variant for another would run on this one all the
  same, and a test of it would test nothing.
- **To every caller the variants are one procedure.** In the graph of
  calls the method of the procedure's name calls each variant, so a
  caller has room beneath it for the deepest; what the procedure does to
  an argument is what any variant does; and the project's summary holds the
  procedure once.

### A project file is written only when asked

A run told to scaffold, `TranslationRunOptions.Scaffold` or the command's
`--scaffold`, writes a project file of the project's name in its folder, the
folder of its summary, where there is none, and a `Program.cs` where it has
a main program, which makes it an executable: a whole project from nothing,
which from then on is whoever's has it. What of the translation lies outside
that folder, which the SDK does not find by itself, the project file
includes. What a scaffold writes is the run's to say, as all of it is the
project's once it is written:

- **An executable has one entry.** With several main programs the run
  names the one its program starts with, and until it does the scaffold
  is refused.
- **The framework** is .NET 10's unless the run gives another.
- **The runtime is referred to in one of three ways.** By default as its
  package, in the translator's own version, which needs nothing of the
  repository and holds wherever the project is put. As a project, where
  the options give its path. Or as its package with no version, where the
  options say to omit it and the version comes from elsewhere: central
  package management is the usual case, which refuses a reference that
  carries a version and names it in a list of the repository's. It is
  asked for and never worked out, because a reference that nothing gives
  a version does not fail: the restore warns and takes the lowest version
  there is.
- **Each project it calls into that has a project file** is referred to
  by it.

### What a translation does beyond translating is a plugin's

Mending one routine for the platform it runs on, adding a licence notice to
every file, writing a report: none of it is the translator's to know. A
plugin is a class of its own assembly that implements `ITranslationPlugin`,
and is called before and after each stage, reading, analysis and writing,
with one `TranslationContext` that holds more as the run goes. It can bring
whatever it needs, a C# syntax tree and its rewriters among them, and the
translator depends on none of it. It changes the files in `BeforeWrite`,
before they are written: what it makes is what is written, so a changed
plugin rewrites the files it changes and no others, with no `--force`; and
what it reports is one of the translation's messages, with a file and a
line, so an error stops the run before anything is written. A step of a
build that is no change to the translation, packing or checking say, is
MSBuild's own: a target with `AfterTargets="TranslateFortran"` runs after
the translation and before the compiler, translated or up to date.

Settings once listed commands to run after a translation, `onSuccess`,
told in their environment which files were written. A command could change
a file only once it was written, so the translator had to keep what a
command changed until the FORTRAN behind it did, and a changed command
needed every file written again to reach them; it reported nothing a build
could point to; and it ran a program a build step already could. Plugins
and the build's own targets took its place.

- **Named in three places, and loaded once.** The settings' `plugins`,
  paths from their folder that may name variables; `--plugin` on the
  command line; and in a build, a project reference with
  `ReferenceOutputAssembly="false"` and `OutputItemType="FortraniaPlugin"`,
  the SDK's own way to have a project built first and its assembly handed
  over and not compiled against, as an analyzer is. A program that
  translates through `Translator` may also pass plugins it made. An
  assembly named twice is loaded once, and it and its `.deps.json` are
  among what the run read, so a build translates again when a plugin is
  built again. In a build, the reference is the way: a path in the settings
  to a build's output depends on the configuration it was built in.
- **Each assembly is loaded apart, and shares one assembly with the
  translator**, the one that defines the interface, so that both mean the
  same type by it; anything else is the plugin's, found as its
  `.deps.json` says, so two plugins may bring two versions of one library.
  A plugin with packages of its own sets `EnableDynamicLoading`, which
  copies them beside its assembly. It runs in the translator's process
  with the translator's runtime, `net10.0`, and is trusted as the
  settings that name it are, as a project file is trusted with the
  targets it imports: whoever can change either can run code in the build.
- **Called in the order each gives**, `Order`, zero unless it says, and
  in the order given where two give the same. A plugin may change only what
  its method says, today the files' text before they are written, whose
  first line stays the one that says a file was generated, since that is
  what lets a later run remove it. An exception a plugin throws is an error
  naming it and the point.
- **The contract lives in the translator's assembly for now**, in a
  namespace of its own, `Fortrania.Plugins`, so that moving
  it to a package of its own when it is settled changes no plugin's
  source. The stages before writing give the projects and messages and
  nothing of the analysis yet: what they hand a plugin is to be shaped by
  a plugin that needs it, and the tree the writers work on waits for *A
  tree between the analysis and the writers*, in the plan, before any
  plugin sees it.
- **What the translator's assembly makes public is what runs a
  translation and what a plugin is handed**, and nothing of how it
  translates: `Translator`, its options and the settings, the projects,
  the result with its messages and what it found of a program's layout,
  and the plugin's interface, context and files. The lexer, the
  statements, the symbols, the analysis and the writers are internal,
  since a type made public is a promise to keep, and nothing outside the
  translator is written against them. A plugin loses nothing by it: it
  never was handed any of them. One that comes to need a part of the
  analysis is given it through its context, as the bullet above says,
  and that part is made public then.

### A path may name a variable, so that a shared settings file names no machine

Wherever the settings give a path, `$(Name)` stands for a value looked for
first in a local settings file beside them, of the same name with `.local`
before the extension and meant to stay out of version control, then in the
environment, then under `variables` in the settings. Where a translation's
sources are on one machine is said there, and never in the file that is
shared. A variable with no value anywhere is reported before anything is
read.

### A variable can say where to download the folder it names

Besides a value, a variable may give an archive's address, its SHA-256 hash
and how many leading folders to drop. When the folder is not there, it is
filled before anything is read; when it is, nothing is fetched, so a
developer's own link to the sources wins and a fresh checkout on a build
server fetches them. The hash is required, and an archive whose hash differs
is refused, so what is translated is always what was named. The archive is
written and expanded beside the folder and moved into place at the end, so
an interrupted fetch leaves no folder that looks whole; an entry whose path
would leave the folder is refused, and links in it are passed over. A value
given by the local settings file or the environment is somebody's own folder
and is used as it is. The formats are those .NET reads by itself, zip, tar,
and tar compressed with gzip, and one it does not: tar compressed by the
`compress` program of Unix, a name ending in `.tar.Z`, which archives of
FORTRAN from the years of the language are still handed out in.
`UnixCompressDecoder` reads that one, some two hundred lines: a table of
strings built as the data is read, with codes that widen from nine bits to
sixteen, and what is left of eight codes passed over at each change of
width, as the program wrote them. It is set against an archive the format's
own writer made, which is a test, and was set against two real archives of
several megabytes, which gave what another reader of the format gives, byte
for byte.

A run can be forced, and then writes every translated file again and lists
it as written, whatever is on disk, for a rebuild that is to start from
nothing.

### A translated file says what it was translated from, and no more

Its header names the program unit and the file it came from, without a
folder, so that nothing of the machine it was translated on is in it, and no
date, so that the same sources give the same bytes, and no version of the
translator, so that a new translator changes only the files whose
translation it changes. What a particular library has to say in its files, a
licence notice say, is added by a plugin.

### The source's comments are carried, where they stand

A comment says what the code beside it is for, and a routine of the
reference sources opens with its documentation, the disclaimer their
publisher's rules require among it; a translation without them is harder to
read and is not allowed to be published. Each comment line becomes a `//`
line at the indentation of the code it comes before, with the text after the
comment character less the indentation the lines of its block share: in
fixed form that indentation stood for the code's, which the C# has its own
of, and what is lined up within the block stays lined up. Line comments with
a space are C#'s own, StyleCop's SA1005; `f2c` writes `/* */` since C had no
other, and a block comment would need its text kept from holding `*/`. A
blank line stays one, and a run of them is one; a block of comments that
follows code has one before it, as SA1515 asks, and one that comes before a
closing brace has none after it. Where the code does not stand where the
source has it, the comments go where it does: those before the statement
that names a procedure go before its method, those up to the first
executable statement go at the top of the method before what it declares,
since declarations are gathered there; those before an `ELSE` go inside the
arm it opens, and those after the last `END` of a file follow the last
method. An entry point's method has the comments that follow its `ENTRY`.
Comments of an include file are the include file's, and are not carried into
each unit that includes it. Of the reference sources and their tests,
811,320 comment lines, each is carried once; the main and support libraries'
translation grows from 12 to 37 MB.

### A file is written where it is not already what the translation makes of it

Its text is compared with the file on disk, line endings aside, since a
checkout may change them: a file the translation does not change keeps its
time and is not compiled again, one changed by hand is put right, and one
that is gone is written. Each settings file's folder of translated sources
lists its files in a manifest, `Generated/.fortrania-manifest.json`, by
source and by name with no folder, so that it may be committed with them. It
is what says a translation is all there, to be compiled in place of sources
that are not; a manifest that cannot be read says nothing is. Its name is
one no settings file has, so a folder of translated sources is never taken
for settings. A file's first line says it was generated, which is how a file
the translator no longer makes is told from one somebody wrote.

The settings files, the command line and the build step all read into the
same description, kept in the translator's library and not in any of them.

[*What crosses program units is a summary, not a tree*]: analysis.md#what-crosses-program-units-is-a-summary-not-a-tree
[*A project translates its FORTRAN as it builds*]: tooling.md#a-project-translates-its-fortran-as-it-builds
