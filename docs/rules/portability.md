# Portability

Applies when reading or writing binary data, using hardware intrinsics,
writing a test whose expected values depend on the byte order, or touching
anything that differs by operating system, processor or byte order.

## The rule

**One build of the runtime, and one translation of a program, runs
everywhere .NET does**, little-endian and big-endian, x64 and ARM64,
Windows, Linux and macOS. Nothing is decided when a program is translated
that its FORTRAN sources decide per platform; it is decided when the
program runs or made not to matter.

## Byte order

**Hand-written code never assumes a byte order.** A file format that
records its own byte order, as the binary files of the reference sources
do, is converted by the code that reads it, and that code is translated
with the rest.

**What a program sees as bytes follows the machine's order; what it sees
only as numbers is the same on every machine.** A program built by the
reference compiler reads the bytes of its own memory in the order of the
machine it runs on, and the runtime does the same wherever a program can
see them:

- a Hollerith constant given to a number, which `Fortran.Hollerith<T>`
  reads in the machine's order;
- storage that `EQUIVALENCE` shares between text and a number, or between
  numbers of two types, and a number passed where a procedure takes
  another type;
- an unformatted record and its counts, written in the machine's order
  unless `CONVERT=` names one, where `NATIVE` is the machine's order and
  `SWAP` the other.

Where a program sees only numbers, the answer does not depend on the
machine. `RANDOM_SEED` takes the seed's integers in one fixed layout, so a
seed gives the same numbers everywhere, where the reference compiler's
differ on a big-endian machine:
[`random-seed-byte-order`](../../VARIANCES.md#random-seed-byte-order).

**How hand-written code turns bytes into numbers:**

- Where it turns bytes into a wider type or back, it goes through
  `System.Buffers.Binary.BinaryPrimitives`, checks
  `BitConverter.IsLittleEndian`, or reads in the machine's order because
  the machine's order is what is meant, as a record's count is. It never
  reinterprets a span as a wider type on the assumption that the machine
  is little-endian.
- Reading bytes as a wider type is free of the order where the value is
  only copied, compared for equality, or compared with a value whose bytes
  are all alike, as the runtime's text routines compare with blanks. A
  comparison for order, a shift or any other arithmetic is not.
- A number is taken from the assembly's image, which stores constant data
  little-endian, only through a span of constants the compiler gives,
  never by reading the image's bytes as a wider type. The compiler calls
  `RuntimeHelpers.CreateSpan` for such a span, which leaves the order to
  the runtime: on a big-endian machine Mono gives a copy in that order.
  It makes the copy once, in the memory it keeps for the class and not on
  the heap the collector moves, and writes its address into the code it
  compiles, so the address never moves while the assembly is loaded
  (dotnet/runtime, `src/mono/mono/metadata/class.c`,
  `mono_field_get_rva`, and `src/mono/mono/mini/intrinsics.c`,
  `CreateSpan`). The runtime's `FortranConstantArrayTests` check it on
  the emulated machine. A character constant is bytes, and its address is
  taken as it stands: [*A character constant's address is taken as it
  stands*](../design/emitted-code.md#a-character-constants-address-is-taken-as-it-stands).
- A new file is written in the byte order of the machine writing it, as a
  program built by the reference compiler writes it.

**A test says which order it means.** A test whose expected value is bytes
in the machine's order builds them in that order, as the runtime's tests do
through `MachineBytes`, or names the order it means. A test whose expected
value depends on the order gives one for each, as the reference compiler's
programs print on each. Bytes taken on a little-endian machine and written
into a test as they stood are the mistake to avoid: on a big-endian
machine, a record's count of 33 written little-endian reads as 553,648,128,
and the test sets out to read half a gigabyte.

**What the reference compiler does on each order**, measured with gfortran
on x64 Linux and on s390x Linux under QEMU:

| What the program prints | x64 | s390x |
|---|---|---|
| The bytes of the integer 1 | `01 00 00 00` | `00 00 00 01` |
| `4HABCD` given to an integer, in hexadecimal | `44434241` | `41424344` |
| An integer sharing the storage of `'ABCD'` by `EQUIVALENCE` | `44434241` | `41424344` |
| `TRANSFER` of the double precision 1 to two integers | `00000000 3FF00000` | `3FF00000 00000000` |
| An unformatted record of the integer 258 | `04 00 00 00 02 01 00 00 04 00 00 00` | `00 00 00 04 00 00 01 02 00 00 00 04` |
| The same, with `CONVERT='LITTLE_ENDIAN'` or `'BIG_ENDIAN'` | the order named | the order named |
| The first reals after `RANDOM_SEED(PUT=)`, as bits | `3EF9768A 3C541D80 3F438513` | `3F0C2B73 3DACB218 3EDA8D60` |

## Where a program differs by platform

FORTRAN sources often come in a variant for each platform and compiler, as
the reference sources do, where a few routines in a hundred differ. The
translator works from one copy, the base, and takes from another platform's
only the units a source's settings name. What differs is of three kinds,
and each has one answer:

| What differs | Here |
|---|---|
| What the compiler's library does for the program: how a line of text ends, how the process exits, how a line reaches the screen | the runtime's, decided when the program runs: it reads either line ending and writes the line ending of the system its context is on, the machine's unless the context is told another |
| What the language leaves to the compiler: whether a character's code can be negative | one answer everywhere: a character is an unsigned byte |
| What the language leaves to the processor: its character set, which `CHAR`, `ICHAR` and the order of two values follow | one answer everywhere: ASCII, so `CHAR` is `ACHAR`, as on every machine .NET runs on; a program that counts on EBCDIC's codes or order behaves as on an ASCII machine. A setting for another set is an idea: [`IDEAS.md`](../../IDEAS.md#a-character-set-for-the-processor-a-program-was-written-on-ebcdic-among-them) |
| What the program says of the platform itself: a name it reports, a limit it sets | a variant of the unit for each platform, which the library chooses between when it is made, from its context; [*A source may take a routine from another platform's copy, and its library chooses which runs*](../design/translation.md#a-source-may-take-a-routine-from-another-platforms-copy-and-its-library-chooses-which-runs). A step after the translation that rewrites the unit is the other way, for an answer no platform's copy gives |

A unit that differs by platform is never translated as it stands and left
so: that would freeze one platform's answer into a translation that runs on
all of them.

## Alignment

**What the translator places is aligned to its type, except where the
source fixes the place.** The instance's block comes from the allocator,
aligned for any type; the emitter puts each variable kept there at a
multiple of its element size, up to 8; and the stack is the just-in-time
compiler's, aligned likewise. The layout is worked out when translating,
so it is the same on a 32-bit processor as on a 64-bit one. There are two
exceptions:

- `EQUIVALENCE` fixes in bytes where each of the variables it joins
  begins, and the language lets one begin where its type would not be
  aligned.
- A call may pass a number of one type where the procedure takes another,
  an `INTEGER` array element for a `DOUBLE PRECISION` argument; the
  procedure then reads an 8-byte value at a multiple of 4.

**x64 and ARM64 read such a place as it stands**, any type from any
address, at most a little slower where it crosses a cache line, so the
translation reads and writes it like any other.

**32-bit ARM may not.** .NET runs on it under Linux, and there a
floating-point load or store, or a 64-bit integer loaded as a pair of
words, needs an address that is a multiple of 4; one that is not can stop
the program with a bus error. This is from what is known of the
processor, and has not been run: no such machine is available to the
build. Every type the translator handles is 4 or 8 bytes, so a call that
passes one type for another stays on a multiple of 4; only an
`EQUIVALENCE` that shares a `CHARACTER` variable with a number, which the
standard forbids and the translator accepts, can go below it.

**32-bit ARM is not a target of the published packages.** *The rule*
above does not name it, nothing is tested on it, and no package is made
for it; whoever needs it translates their program for it themselves.

**The translator is still to write such a place so that it runs there.**
`PLANNED.md`, [*A variable off its alignment is read as unaligned*][], has the
plan; it is not built. The reference sources do not need it: `EQUIVALENCE`
puts no variable of theirs off its alignment, and a translation's report of
such places, `TranslationResult.UnalignedPlaces`, says so each time.

## Intrinsics

Every use of a hardware intrinsic has a path for hardware without it. Prefer
the cross-platform `Vector128<T>`, `Vector256<T>` and `Vector512<T>` API, which
serves x64 and ARM64 from one implementation, over an instruction set named
directly; name one directly only where a measurement shows the difference. A
vector path that depends on element order within a lane is checked on both
byte orders, by *How big-endian is checked* below, or guarded so that
big-endian machines take the scalar path.

## How big-endian is checked

**The workflow `Platforms`, asked for `s390x`, runs the tests on an
emulated big-endian machine**, an s390x Linux under QEMU, in a container
on an x64 runner. It is the check on demand that takes the unit tests on
a machine the build does not run on, and s390x is the one of its
machines that no runner of the host is: the others are runners, on which
it builds and tests as a pull request does. The
runtime's, the translator's and the command's tests are built on the
runner and run there, each project in a job of its own; the translator's
and the command's translate programs, compile them and run them there, end
to end. The build's tests are left out, since they drive a whole SDK. It is
started by hand, from the repository's Actions, at a checkpoint and before
a change to a path under *Byte order* is merged, and never by a change: a
run takes a few minutes, against the seconds the tests take on the runner.

**.NET on s390x is Mono's runtime**, Ubuntu's build of it, and not the one
.NET runs on elsewhere. A failure there may be Mono's and not the byte
order's, and under Mono a character constant is not read-only:
[*A store the language forbids does what it does in a compiled
program*](../design/emitted-code.md#a-store-the-language-forbids-does-what-it-does-in-a-compiled-program).

What the workflow needs, each learned from a run that failed without it:

- **QEMU 11.0 or later.** Before it, QEMU has no `DIVIDE TO INTEGER`, the
  instruction Mono takes for `MOD` of two reals, and a program that asks
  for one stops. The runner's Ubuntu has 8.2, so the workflow installs QEMU
  in a container of Ubuntu 26.10 and registers it with the flag that keeps
  the emulator open for every container after.
- **The images from Amazon's copy of the official Ubuntu images**, since
  Docker Hub refuses a runner's pulls at times.
- **The ASP.NET Core runtime beside .NET's**, since the test projects take
  that framework.
- **The tests run as the runner's user.** Root may write a file that may
  only be read, which two tests check is refused.
- **The order is checked with `od`**, since `lscpu` there reports the order
  of the runner's own system.

**Emulation is not hardware.** Nothing has run on a big-endian processor
itself, and a fault of QEMU's or of Mono's port shows as a failure here.
Wherever compatibility is claimed, say that it has been run under
emulation and not on big-endian hardware. 32-bit ARM, under *Alignment*
above, is neither run nor emulated.

[*A variable off its alignment is read as unaligned*]: ../planned/emitted-code.md#a-variable-off-its-alignment-is-read-as-unaligned
