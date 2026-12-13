# Features

What of the language Fortrania translates, standard by standard. A row is
one feature as its standard has it, and says whether a program that uses
it is translated.

**Each row with a probe is checked.** A probe is a small program that uses
the feature and nothing else that is in doubt; they are in
`libraries/core/test/Dracocephalum.Fortrania.Tests/Features/Probes`, one
file each under the name in the row. A test translates every probe and
fails where a row says otherwise: a feature that is built makes its row's
test fail until the row says done. Each probe marked done or in part was
also run once, and printed what the reference compiler's program
printed.

- **done**: the probe translates, and what it prints is what the
  reference compiler's prints.
- **in part**: the probe is the part that is built; the note says what
  is not.
- **not yet**: the translator refuses the probe, or a function it uses
  is none it knows.

**A row is added with its probe**: a file of the row's name in that
folder, `.f` for fixed form and `.f90` for free, that prints something
by a format of its own, and is run once under the reference compiler
and as translated before the row says done.

A feature that is done may still differ from the reference compiler in a
corner; [`VARIANCES.md`](VARIANCES.md) has those. What is planned for a
feature that is not built, and in what order, is in
[`PENDING.md`](PENDING.md) and [`ROADMAP.md`](ROADMAP.md).

## How much of each standard

A standard is counted by the rows here, which are its features as this
document cuts them and no measure of the work in each. The later
standards are listed by their largest features only.

| Standard | Done | In part | Not yet | Rows |
|---|---|---|---|---|
| FORTRAN 66 and before | 2 | 0 | 2 | 4 |
| FORTRAN 77 | 43 | 0 | 2 | 45 |
| Extensions to FORTRAN 77 in wide use | 4 | 0 | 2 | 6 |
| Fortran 90 | 33 | 1 | 46 | 80 |
| Fortran 95 | 3 | 0 | 6 | 9 |
| Fortran 2003 | 1 | 0 | 10 | 11 |
| Fortran 2008 | 0 | 0 | 8 | 8 |
| Fortran 2018 | 0 | 0 | 3 | 3 |
| Fortran 2023 | 0 | 0 | 4 | 4 |

## FORTRAN 66 and before

### FORTRAN 66 and before: Text in numbers

| Feature | Status | Probe | Note |
|---|---|---|---|
| Hollerith constants in `DATA`, text kept in numbers | done | `hollerith-data` |  |
| A Hollerith constant as an argument | done | `hollerith-call` |  |

### FORTRAN 66 and before: Control

| Feature | Status | Probe | Note |
|---|---|---|---|
| A `DO` loop that runs at least once, as a setting | not yet |  | A setting, so no probe: a loop of FORTRAN 77 may run no turn, and that is what is written. |
| A jump out of a `DO` loop and back into it | not yet | `extended-range` | A jump into a loop from outside it is refused. |

## FORTRAN 77

### FORTRAN 77: Source form

| Feature | Status | Probe | Note |
|---|---|---|---|
| Fixed form: statements in columns 7 to 72, labels in 1 to 5 | done | `fixed-form` |  |
| Continuation lines, by a character in column 6 | done | `continuation` |  |
| Comment lines, by `C` or `*` in column 1, and blank lines | done | `comment-lines` |  |

### FORTRAN 77: Types

| Feature | Status | Probe | Note |
|---|---|---|---|
| `INTEGER`, `REAL` and `DOUBLE PRECISION`, with arithmetic that mixes them | done | `integer-real` |  |
| `COMPLEX`, its constants, arithmetic and functions | done | `complex` |  |
| `LOGICAL`, with `.AND.`, `.OR.`, `.NOT.`, `.EQV.` and `.NEQV.` | done | `logical` |  |
| `CHARACTER` of a fixed length, with concatenation and substrings | done | `character` |  |
| Character comparison, with `LGE`, `LGT`, `LLE`, `LLT`, `INDEX`, `ICHAR` and `CHAR` | done | `character-compare` |  |

### FORTRAN 77: Declarations

| Feature | Status | Probe | Note |
|---|---|---|---|
| `IMPLICIT`, and the types the first letter of a name gives | done | `implicit` |  |
| `PARAMETER`, with constant expressions | done | `parameter` |  |
| Arithmetic on complex values in a `PARAMETER` | not yet | `complex-constant-expression` |  |

### FORTRAN 77: Arrays

| Feature | Status | Probe | Note |
|---|---|---|---|
| Arrays of up to seven dimensions, with lower bounds | done | `dimension` |  |
| Arrays whose bounds are arguments, and of assumed size | done | `adjustable-array` |  |

### FORTRAN 77: Storage

| Feature | Status | Probe | Note |
|---|---|---|---|
| `COMMON`, blank and named, shared by program units | done | `common` |  |
| `BLOCK DATA`, giving a common block its first values | done | `block-data` |  |
| `EQUIVALENCE`, two names for one storage | done | `equivalence` |  |
| `SAVE`, a variable kept from call to call | done | `save` |  |
| `DATA`, with repeat counts and implied `DO` loops | done | `data` |  |

### FORTRAN 77: Control

| Feature | Status | Probe | Note |
|---|---|---|---|
| `GO TO` a label | done | `goto` |  |
| Computed `GO TO` | done | `computed-goto` |  |
| `ASSIGN` and assigned `GO TO` | done | `assigned-goto` |  |
| Arithmetic `IF` | done | `arithmetic-if` |  |
| Logical `IF`, and block `IF` with `ELSE IF` and `ELSE` | done | `block-if` |  |
| `DO` with a label: a step, a step below zero, and no turn at all | done | `do-loop` |  |
| `DO` with a variable that is `REAL` or `DOUBLE PRECISION` | done | `do-real` |  |
| `STOP`, and `CONTINUE` | done | `stop-pause` |  |
| `PAUSE` | done | `pause` | Not run against the reference compiler, whose program waits at the keyboard. |

### FORTRAN 77: Procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| `SUBROUTINE` and `FUNCTION`, with arguments passed by reference | done | `subroutine-function` |  |
| Statement functions | done | `statement-function` |  |
| `ENTRY`, a second way into a procedure | done | `entry` |  |
| Alternate `RETURN`, to a label the caller passes | done | `alternate-return` |  |
| A subroutine with alternate returns passed as an argument | not yet | `alternate-return-argument` |  |
| A procedure passed as an argument, by `EXTERNAL` | done | `procedure-argument` |  |
| An intrinsic function passed as an argument, by `INTRINSIC` and its specific name | done | `intrinsic-argument` |  |
| A function that gives text, and arguments of assumed length, `CHARACTER*(*)` | done | `character-function` |  |
| The intrinsic functions, by generic and by specific name | done | `intrinsics` |  |

### FORTRAN 77: Input and output

| Feature | Status | Probe | Note |
|---|---|---|---|
| Formatted `WRITE` and `PRINT`, with `FORMAT` statements | done | `formatted-io` |  |
| The edit descriptors `I F E D G A L X T / : S P H` and groups that repeat | done | `edit-descriptors` |  |
| List-directed input and output, `*` | done | `list-directed` |  |
| Internal files: `READ` from and `WRITE` to a character variable | done | `internal-file` |  |
| Sequential files, formatted and unformatted, with `OPEN`, `CLOSE`, `REWIND`, `BACKSPACE` and `ENDFILE` | done | `sequential-file` |  |
| Direct access files, by record number | done | `direct-file` |  |
| `INQUIRE`, by unit and by file | done | `inquire` |  |
| `IOSTAT=`, `ERR=` and `END=` | done | `io-status` |  |
| Hollerith text in a `FORMAT`, `nH` | done | `hollerith-format` |  |

## Extensions to FORTRAN 77 in wide use

### Extensions to FORTRAN 77 in wide use: Source form

| Feature | Status | Probe | Note |
|---|---|---|---|
| Tab-form source, a tab in place of the first six columns | not yet | `tab-form` |  |
| `INCLUDE` lines, a file of declarations drawn into a unit | done |  | No probe, which would need a second file; `SymbolTableBuilderTests` has it. |

### Extensions to FORTRAN 77 in wide use: Types

| Feature | Status | Probe | Note |
|---|---|---|---|
| Sizes after a type, as `REAL*8`, `INTEGER*4`, `COMPLEX*16` and `LOGICAL*4` | done | `real-star-8` |  |
| Integers of other sizes, `INTEGER*8`, `INTEGER*2` and `INTEGER*1` | not yet | `integer-star-8` | An integer is 32 bits. |
| `DOUBLE COMPLEX`, and its functions `DCMPLX`, `DCONJG`, `DIMAG` | done | `double-complex` |  |

### Extensions to FORTRAN 77 in wide use: Procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| The procedures compilers add: `EXIT`, `IARGC`, `GETARG`, `GETENV`, `FLUSH`, `SYSTEM` | done | `system-procedures` | The context supplies them. |

## Fortran 90

### Fortran 90: Source form

| Feature | Status | Probe | Note |
|---|---|---|---|
| Free form: statements anywhere on a line, `&` to continue, `!` comments, `;` between statements | done | `free-form` |  |
| Names of up to 31 characters, with underscores, in either case | done | `long-names` |  |

### Fortran 90: Expressions

| Feature | Status | Probe | Note |
|---|---|---|---|
| Relational operators as symbols: `==`, `/=`, `<`, `<=`, `>`, `>=` | done | `relational-symbols` |  |
| Character constants in double quotes | done | `double-quotes` |  |
| Binary, octal and hexadecimal constants in `DATA` | not yet | `boz-constants` |  |

### Fortran 90: Declarations

| Feature | Status | Probe | Note |
|---|---|---|---|
| Declarations with `::` and attributes: `DIMENSION`, `PARAMETER`, `SAVE`, `EXTERNAL`, `INTRINSIC` | done | `entity-declarations` |  |
| A first value given where a variable is declared | not yet | `initial-values` |  |
| `IMPLICIT NONE` | done | `implicit-none` |  |
| Kinds: `REAL(KIND=k)`, `SELECTED_REAL_KIND`, `SELECTED_INT_KIND`, `KIND`, and constants as `1.0_wp` | done | `kind-parameters` |  |
| `CHARACTER(LEN=n)` and `CHARACTER(n)` | done | `character-len` |  |

### Fortran 90: Derived types

| Feature | Status | Probe | Note |
|---|---|---|---|
| Derived types: defined, declared, their components read and set | not yet | `derived-types` |  |
| Structure constructors, and assignment of a whole structure | not yet | `structure-constructors` |  |
| Arrays of structures, structures in structures, and array components | not yet | `derived-type-arrays` |  |
| Structures as arguments and as function results | not yet | `derived-type-arguments` |  |
| `SEQUENCE` types, and structures in `COMMON` and `EQUIVALENCE` | not yet | `sequence-types` |  |

### Fortran 90: Control

| Feature | Status | Probe | Note |
|---|---|---|---|
| `DO` ended by `END DO`, with `EXIT` and `CYCLE` | done | `do-end-do` |  |
| `DO WHILE` | done | `do-while` |  |
| A `DO` with no control, which `EXIT` leaves | not yet | `do-forever` |  |
| Names on `DO`, `IF` and `SELECT CASE`, and `EXIT` or `CYCLE` of a named loop | not yet | `named-constructs` |  |
| `SELECT CASE` on an integer, with lists, ranges and `CASE DEFAULT` | done | `select-case` |  |
| `SELECT CASE` on a character value or a logical | done | `select-case-character` |  |
| A `DO` that names a label, ended by an `END DO` that has it | done | `end-labels` |  |

### Fortran 90: Arrays

| Feature | Status | Probe | Note |
|---|---|---|---|
| Assignment of whole arrays, and arithmetic on them element by element | done | `whole-array` |  |
| Array sections, with a step | done | `array-sections` |  |
| Array constructors, `(/ ... /)` | done | `array-constructors` |  |
| Implied `DO` loops in an array constructor | not yet | `array-constructor-do` |  |
| Intrinsic functions applied to an array, element by element | done | `elemental-intrinsics` |  |
| `WHERE`, as a statement and as a block with `ELSEWHERE` | not yet | `where` |  |
| Vector subscripts, an array of places as a subscript | not yet | `vector-subscripts` |  |
| Automatic arrays, a local array sized by an argument | done | `automatic-arrays` |  |
| Allocatable arrays of a routine, with `ALLOCATE`, `DEALLOCATE` and `STAT=` | done | `allocatable-local` | On a descriptor; `DESIGN.md` has how. |
| `ALLOCATED`, asking whether an array is allocated | not yet | `allocated` |  |
| Allocatable arrays that are saved or belong to a module | not yet | `allocatable-saved` |  |
| Arguments of assumed shape, `A(:,:)`, with an explicit interface | not yet | `assumed-shape` |  |
| Functions that give an array | not yet | `array-functions` |  |
| `SIZE`, `SHAPE`, `LBOUND` and `UBOUND` | not yet | `array-inquiry` |  |
| `MAXVAL`, `MINVAL`, `MAXLOC` and `MINLOC` of an array of one dimension | done | `maxloc-maxval` |  |
| `SUM` and `PRODUCT` | not yet | `sum-product` |  |
| `DOT_PRODUCT`, `MATMUL` and `TRANSPOSE` | not yet | `dot-matmul` |  |
| `RESHAPE` | not yet | `reshape` |  |
| `ANY`, `ALL` and `COUNT` | not yet | `any-all-count` |  |
| `PACK`, `UNPACK`, `MERGE`, `SPREAD`, `CSHIFT` and `EOSHIFT` | not yet | `pack-merge` |  |
| `TRANSFER`, storage read as another type | in part | `transfer` | With its size given, in an assignment over arrays and as an argument; not yet for one value. |

### Fortran 90: Pointers

| Feature | Status | Probe | Note |
|---|---|---|---|
| `POINTER` and `TARGET`, with `=>`, `ASSOCIATED` and `NULLIFY` | not yet | `pointers` |  |
| Pointers to arrays and to sections, and memory allocated for a pointer | not yet | `pointer-arrays` |  |
| Structures that point at one another, as in a list | not yet | `linked-structures` |  |

### Fortran 90: Procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| Internal procedures that use nothing of the unit they stand in | done | `internal-procedures` | Written as a procedure beside the unit. |
| Internal procedures that use the variables of the unit they stand in | not yet | `host-association` |  |
| `RECURSIVE` subroutines | done | `recursive` | A setting says what a unit reached again meets. |
| `RESULT`, a name for what a function gives | not yet | `result-clause` |  |
| `RECURSIVE` functions | not yet | `recursive-function` |  |
| `INTENT(IN)`, `INTENT(OUT)` and `INTENT(INOUT)` | done | `intent` |  |
| `OPTIONAL` arguments and `PRESENT` | not yet | `optional-arguments` |  |
| Arguments given by name | not yet | `keyword-arguments` |  |
| `INTERFACE` blocks that describe a procedure of another unit | not yet | `interface-blocks` |  |
| Generic names: one name for several procedures of a module, chosen by the arguments | done | `generic-interfaces` |  |
| Operators and assignment defined for a type, `INTERFACE OPERATOR` and `ASSIGNMENT` | not yet | `operator-overloading` |  |

### Fortran 90: Modules

| Feature | Status | Probe | Note |
|---|---|---|---|
| Modules that hold named constants, and `USE` | done | `module-constants` |  |
| Modules that hold procedures, after `CONTAINS` | done | `module-procedures` |  |
| Modules that hold variables, shared by what uses them | not yet | `module-variables` |  |
| `USE` with `ONLY` and with names changed, `=>` | done | `use-only-rename` |  |
| `PUBLIC` and `PRIVATE` | not yet | `public-private` |  |

### Fortran 90: Input and output

| Feature | Status | Probe | Note |
|---|---|---|---|
| `NAMELIST` | not yet | `namelist` |  |
| Input and output that does not end the record, `ADVANCE='NO'` | not yet | `non-advancing` |  |
| The edit descriptors `B`, `O`, `Z`, `ES` and `EN` | not yet | `new-edit-descriptors` | Translates; the runtime refuses the format as the program runs. |
| `OPEN` with `POSITION=`, `ACTION=`, `STATUS='REPLACE'`, `DELIM=` and `PAD=` | not yet | `open-specifiers` |  |
| `INQUIRE` of how long a record of a list is, `IOLENGTH=` | not yet | `inquire-iolength` |  |

### Fortran 90: Intrinsic procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| What a type can hold: `HUGE`, `TINY`, `EPSILON`, `RADIX`, `DIGITS`, `MAXEXPONENT`, `MINEXPONENT` | done | `numeric-inquiry` |  |
| `PRECISION` and `RANGE` | not yet | `precision-range` |  |
| `EXPONENT`, the power of two of a number | done | `floating-parts` |  |
| The other parts of a number: `FRACTION`, `NEAREST`, `SPACING`, `SCALE`, `SET_EXPONENT`, `RRSPACING` | not yet | `floating-parts-rest` |  |
| `CEILING` and `FLOOR` | done | `rounding-functions` |  |
| `MODULO` | not yet | `modulo` |  |
| Text: `TRIM`, `ADJUSTL`, `ADJUSTR`, `REPEAT`, `SCAN`, `VERIFY`, `ACHAR`, `IACHAR`, and `INDEX` from the back | not yet | `character-functions` |  |
| `LEN_TRIM` | done | `len-trim` |  |
| Bits: `IAND`, `IOR`, `IEOR`, `NOT` and `ISHFT` | done | `bit-functions` |  |
| Bits tested, set, cleared, taken and moved: `BTEST`, `IBSET`, `IBCLR`, `IBITS`, `ISHFTC`, `MVBITS`, `BIT_SIZE` | not yet | `bit-fields` |  |
| `DATE_AND_TIME` | done | `date-and-time` |  |
| `SYSTEM_CLOCK` | not yet | `system-clock` |  |
| `RANDOM_NUMBER` and `RANDOM_SEED` | not yet | `random-number` |  |

## Fortran 95

### Fortran 95: Arrays

| Feature | Status | Probe | Note |
|---|---|---|---|
| `FORALL`, as a statement and as a block | not yet | `forall` |  |
| An allocatable array of a routine given back when the routine is left | done | `automatic-deallocation` |  |
| `MAXLOC` and `MINLOC` along a dimension of an array of several, and with `MASK=` | not yet | `maxloc-dim` |  |

### Fortran 95: Procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| `PURE` and `ELEMENTAL` procedures | not yet | `pure-elemental` |  |
| The `PURE` prefix on a procedure that is called for one value | not yet | `pure-prefix` |  |

### Fortran 95: Derived types

| Feature | Status | Probe | Note |
|---|---|---|---|
| First values for the components of a type | not yet | `default-initialization` |  |

### Fortran 95: Pointers

| Feature | Status | Probe | Note |
|---|---|---|---|
| `NULL()`, a pointer that points at nothing from the start | not yet | `null` |  |

### Fortran 95: Intrinsic procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| `CPU_TIME` | done | `cpu-time` |  |

### Fortran 95: Input and output

| Feature | Status | Probe | Note |
|---|---|---|---|
| Numbers written as wide as they need, `I0` and `F0.d` | done | `minimal-width` |  |

## Fortran 2003

### Fortran 2003: Objects

| Feature | Status | Probe | Note |
|---|---|---|---|
| Types that extend one another, and procedures bound to a type | not yet | `type-extension` |  |

### Fortran 2003: Working with C

| Feature | Status | Probe | Note |
|---|---|---|---|
| `BIND(C)` and the module `ISO_C_BINDING` | not yet | `c-interoperability` |  |

### Fortran 2003: Intrinsic modules

| Feature | Status | Probe | Note |
|---|---|---|---|
| The module `ISO_FORTRAN_ENV`: the kinds `REAL64`, `INT32` and the rest, and the units of the console | done | `iso-fortran-env` | The kinds; the rest of the module is not looked at. |
| The modules of IEEE arithmetic, as `IEEE_IS_NAN` | not yet | `ieee-modules` |  |

### Fortran 2003: Arrays

| Feature | Status | Probe | Note |
|---|---|---|---|
| Allocatable components, arguments and function results, and an assignment that allocates | not yet | `allocatable-components` |  |
| Array constructors in square brackets | not yet | `square-brackets` |  |

### Fortran 2003: Control

| Feature | Status | Probe | Note |
|---|---|---|---|
| `ASSOCIATE` | not yet | `associate` |  |

### Fortran 2003: Procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| Pointers to procedures, and abstract interfaces | not yet | `procedure-pointers` |  |

### Fortran 2003: Input and output

| Feature | Status | Probe | Note |
|---|---|---|---|
| Stream access, `ACCESS='STREAM'`, and `FLUSH` as a statement | not yet | `stream-io` | Translates; the runtime refuses the `OPEN` as the program runs. |

### Fortran 2003: Intrinsic procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| `GET_COMMAND_ARGUMENT`, `COMMAND_ARGUMENT_COUNT` and `GET_ENVIRONMENT_VARIABLE` | not yet | `command-line` |  |

### Fortran 2003: Declarations

| Feature | Status | Probe | Note |
|---|---|---|---|
| `ENUM`, `PROTECTED`, `VOLATILE`, `IMPORT` and `ASYNCHRONOUS` | not yet | `enum-protected` |  |

## Fortran 2008

### Fortran 2008: Modules

| Feature | Status | Probe | Note |
|---|---|---|---|
| Submodules | not yet | `submodules` |  |

### Fortran 2008: Parallel programs

| Feature | Status | Probe | Note |
|---|---|---|---|
| Coarrays | not yet | `coarrays` |  |

### Fortran 2008: Control

| Feature | Status | Probe | Note |
|---|---|---|---|
| `DO CONCURRENT` | not yet | `do-concurrent` |  |
| `BLOCK`, with declarations of its own | not yet | `block` |  |
| `ERROR STOP`, and `STOP` with any constant | not yet | `error-stop` |  |

### Fortran 2008: Arrays

| Feature | Status | Probe | Note |
|---|---|---|---|
| `CONTIGUOUS`, and arrays of up to fifteen dimensions | not yet | `contiguous` |  |

### Fortran 2008: Intrinsic procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| `NORM2`, `HYPOT`, `ERF`, `GAMMA`, the Bessel functions, `BGE` and the bit shifts, `FINDLOC`, `STORAGE_SIZE` | not yet | `new-intrinsics-2008` |  |

### Fortran 2008: Input and output

| Feature | Status | Probe | Note |
|---|---|---|---|
| `NEWUNIT=`, and `G0` editing | not yet | `newunit` |  |

## Fortran 2018

### Fortran 2018: Working with C

| Feature | Status | Probe | Note |
|---|---|---|---|
| Arguments of assumed rank and assumed type, and the C descriptor | not yet | `assumed-rank` |  |

### Fortran 2018: Parallel programs

| Feature | Status | Probe | Note |
|---|---|---|---|
| Teams, events and collective subroutines for coarrays | not yet |  | No probe. |

### Fortran 2018: Declarations

| Feature | Status | Probe | Note |
|---|---|---|---|
| `IMPLICIT NONE (EXTERNAL)`, and `ERROR STOP` in a pure procedure | not yet | `implicit-none-external` |  |

## Fortran 2023

### Fortran 2023: Expressions

| Feature | Status | Probe | Note |
|---|---|---|---|
| Conditional expressions, `( c ? a : b )` | not yet | `conditional-expressions` |  |

### Fortran 2023: Source form

| Feature | Status | Probe | Note |
|---|---|---|---|
| Lines of up to ten thousand characters, and statements of a million | not yet |  | No probe. |

### Fortran 2023: Declarations

| Feature | Status | Probe | Note |
|---|---|---|---|
| `TYPEOF` and `CLASSOF`, and enumeration types | not yet |  | No probe. |

### Fortran 2023: Procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| `SIMPLE` procedures, and reductions in `DO CONCURRENT` | not yet |  | No probe. |
