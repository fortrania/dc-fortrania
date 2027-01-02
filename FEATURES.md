# Features

What of the language Fortrania translates, standard by standard. A row is
one feature as its standard has it, and says whether a program that uses
it is translated. What Fortrania gives besides, that no standard asks
for, is at the end, under *Beside the language*; and what of a program
is worked out over many elements at once, and in which arithmetic, under
*Optimization*.

## Contents

- [How a row is checked](#how-a-row-is-checked)
- [How much of each standard](#how-much-of-each-standard)
- [FORTRAN 66 and before](#fortran-66-and-before)
- [FORTRAN 77](#fortran-77)
- [Extensions to FORTRAN 77 in wide use](#extensions-to-fortran-77-in-wide-use)
- [Fortran 90](#fortran-90)
- [Extensions to Fortran 90 in wide use](#extensions-to-fortran-90-in-wide-use)
- [Fortran 95](#fortran-95)
- [Fortran 2003](#fortran-2003)
- [Fortran 2008](#fortran-2008)
- [Fortran 2018](#fortran-2018)
- [Fortran 2023](#fortran-2023)
- [Beside the language](#beside-the-language)
- [Optimization](#optimization)

## How a row is checked

**Each row with a probe is checked.** A probe is a small program that uses
the feature and nothing else that is in doubt; they are in
`libraries/core/test/Fortrania.Tests/Features/Probes`, one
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

**The tables below are written from the probes, not by hand.** Each
probe is headed by comment lines that say its row, a key and what it
says after `C>` or `!>`:

    !> feature: `TRANSFER`, storage read as another type
    !> standard: Fortran 90
    !> area: Arrays
    !> status: in part
    !> order: 980
    !> note: With its size given; not yet for one value.
    !> variances: a-name-of-a-variance, another

`order` says where the row stands among all rows, the least first, and an
area stands where its first row does. A row that has no probe is a file
of such lines alone, `.txt`. A test fails where the tables are not what
the headings come to, and writes them where it is run with
`FORTRANIA_WRITE_FEATURES` set to 1; the same test holds the numbers of
the `README.md` against them.

**A row is added with its probe**: a file of the row's name in that
folder, `.f` for fixed form and `.f90` for free, with its heading, that
prints something by a format of its own, and is run once under the
reference compiler and as translated before its heading says done.
A status is changed in the heading, and nowhere else.

A feature that is done may still differ from the reference compiler in a
corner, and its row then links to each such variance, by the name
[`VARIANCES.md`](VARIANCES.md) has it under. What is planned for a
feature that is not built, and in what order, is in
[`PLANNED.md`](PLANNED.md) and [`ROADMAP.md`](ROADMAP.md).

## How much of each standard

A standard is counted by the rows here, which are its features as this
document cuts them and no measure of the work in each. The later
standards are listed by their largest features only.

| Standard | Done | In part | Not yet | Rows |
|---|---|---|---|---|
| FORTRAN 66 and before | 2 | 0 | 2 | 4 |
| FORTRAN 77 | 43 | 0 | 2 | 45 |
| Extensions to FORTRAN 77 in wide use | 7 | 0 | 2 | 9 |
| Fortran 90 | 56 | 7 | 23 | 86 |
| Extensions to Fortran 90 in wide use | 2 | 0 | 0 | 2 |
| Fortran 95 | 5 | 0 | 5 | 10 |
| Fortran 2003 | 3 | 2 | 9 | 14 |
| Fortran 2008 | 4 | 1 | 7 | 12 |
| Fortran 2018 | 0 | 0 | 3 | 3 |
| Fortran 2023 | 0 | 0 | 4 | 4 |

## FORTRAN 66 and before

### FORTRAN 66 and before: Text in numbers

| Feature | Status | Probe | Note |
|---|---|---|---|
| Hollerith constants in `DATA`, text kept in numbers | done | `hollerith-data` | Differs in a corner: [`hollerith-too-long`](VARIANCES.md#hollerith-too-long). |
| A Hollerith constant as an argument | done | `hollerith-call` | Differs in a corner: [`hollerith-as-text-argument`](VARIANCES.md#hollerith-as-text-argument), [`hollerith-short-argument`](VARIANCES.md#hollerith-short-argument). |

### FORTRAN 66 and before: Control

| Feature | Status | Probe | Note |
|---|---|---|---|
| A `DO` loop that runs at least once, as a setting | not yet |  | A setting, so no probe: a loop of FORTRAN 77 may run no turn, and that is what is written. |
| A jump out of a `DO` loop and back into it | not yet | `extended-range` | A jump into a loop from outside it is refused. |

## FORTRAN 77

### FORTRAN 77: Source form

| Feature | Status | Probe | Note |
|---|---|---|---|
| Fixed form: statements in columns 7 to 72, labels in 1 to 5 | done | `fixed-form` | Differs in a corner: [`source-lone-carriage-return`](VARIANCES.md#source-lone-carriage-return), [`source-past-column-72`](VARIANCES.md#source-past-column-72). |
| Continuation lines, by a character in column 6 | done | `continuation` |  |
| Comment lines, by `C` or `*` in column 1, and blank lines | done | `comment-lines` |  |

### FORTRAN 77: Types

| Feature | Status | Probe | Note |
|---|---|---|---|
| `INTEGER`, `REAL` and `DOUBLE PRECISION`, with arithmetic that mixes them | done | `integer-real` |  |
| `COMPLEX`, its constants, arithmetic and functions | done | `complex` |  |
| `LOGICAL`, with `.AND.`, `.OR.`, `.NOT.`, `.EQV.` and `.NEQV.` | done | `logical` | Differs in a corner: [`logical-operand-not-evaluated`](VARIANCES.md#logical-operand-not-evaluated). |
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
| `COMMON`, blank and named, shared by program units | done | `common` | Differs in a corner: [`common-not-aligned`](VARIANCES.md#common-not-aligned), [`common-per-project`](VARIANCES.md#common-per-project). |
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
| `PAUSE` | done | `pause` | Not run against the reference compiler, whose program waits at the keyboard. Differs in a corner: [`pause-asks-the-host`](VARIANCES.md#pause-asks-the-host). |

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
| Formatted `WRITE` and `PRINT`, with `FORMAT` statements | done | `formatted-io` | Differs in a corner: [`io-console-not-connected`](VARIANCES.md#io-console-not-connected), [`io-write-fails-part-way`](VARIANCES.md#io-write-fails-part-way). |
| The edit descriptors `I F E D G A L X T / : S P H` and groups that repeat | done | `edit-descriptors` | Differs in a corner: [`io-g-near-a-limit`](VARIANCES.md#io-g-near-a-limit), [`io-tl-past-last-character`](VARIANCES.md#io-tl-past-last-character). |
| List-directed input and output, `*` | done | `list-directed` |  |
| Internal files: `READ` from and `WRITE` to a character variable | done | `internal-file` | Differs in a corner: [`io-internal-write-past-end`](VARIANCES.md#io-internal-write-past-end), [`io-internal-read-past-end`](VARIANCES.md#io-internal-read-past-end). |
| Sequential files, formatted and unformatted, with `OPEN`, `CLOSE`, `REWIND`, `BACKSPACE` and `ENDFILE` | done | `sequential-file` | Differs in a corner: [`io-unit-not-connected`](VARIANCES.md#io-unit-not-connected), [`io-write-to-read-only`](VARIANCES.md#io-write-to-read-only), [`io-lone-carriage-return`](VARIANCES.md#io-lone-carriage-return), [`io-record-two-gigabytes`](VARIANCES.md#io-record-two-gigabytes), [`io-backspace-bad-count`](VARIANCES.md#io-backspace-bad-count), [`io-record-cut-short`](VARIANCES.md#io-record-cut-short). |
| Direct access files, by record number | done | `direct-file` | Differs in a corner: [`io-direct-read-past-last`](VARIANCES.md#io-direct-read-past-last), [`io-direct-read-unwritten`](VARIANCES.md#io-direct-read-unwritten), [`io-direct-write-too-long`](VARIANCES.md#io-direct-write-too-long). |
| `INQUIRE`, by unit and by file | done | `inquire` | Differs in a corner: [`io-inquire-by-another-path`](VARIANCES.md#io-inquire-by-another-path). |
| `IOSTAT=`, `ERR=` and `END=` | done | `io-status` | Differs in a corner: [`io-after-a-failure`](VARIANCES.md#io-after-a-failure). |
| Hollerith text in a `FORMAT`, `nH` | done | `hollerith-format` |  |

## Extensions to FORTRAN 77 in wide use

### Extensions to FORTRAN 77 in wide use: Source form

| Feature | Status | Probe | Note |
|---|---|---|---|
| Tab-form source, a tab in place of the first six columns | not yet | `tab-form` |  |
| `INCLUDE` lines, a file of declarations or of statements drawn into a unit | done |  | No probe, which would need a second file; `SymbolTableBuilderTests` has it. |

### Extensions to FORTRAN 77 in wide use: Types

| Feature | Status | Probe | Note |
|---|---|---|---|
| Sizes after a type, as `REAL*8`, `INTEGER*4`, `COMPLEX*16` and `LOGICAL*4` | done | `real-star-8` |  |
| Integers of 64 bits, `INTEGER*8` | done | `integer-star-8` |  |
| Integers of other sizes, `INTEGER*2` and `INTEGER*1` | not yet | `integer-star-2` | An integer is of 32 bits or of 64. |
| `DOUBLE COMPLEX`, and its functions `DCMPLX`, `DCONJG`, `DIMAG` | done | `double-complex` |  |
| `IMAG`, the imaginary part, and `COMPLEX`, a complex value of the precision of its parts | done | `imag-complex` |  |

### Extensions to FORTRAN 77 in wide use: Procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| The procedures compilers add: `EXIT`, `IARGC`, `GETARG`, `GETENV`, `FLUSH`, `SYSTEM` | done | `system-procedures` | The context supplies them. Differs in a corner: [`system-runs-nothing-unasked`](VARIANCES.md#system-runs-nothing-unasked), [`command-line-of-the-context`](VARIANCES.md#command-line-of-the-context). |

### Extensions to FORTRAN 77 in wide use: Input and output

| Feature | Status | Probe | Note |
|---|---|---|---|
| A comma between the control list and the list, `WRITE (6, 100), A, B` | done | `comma-before-list` |  |

## Fortran 90

### Fortran 90: Source form

| Feature | Status | Probe | Note |
|---|---|---|---|
| Free form: statements anywhere on a line, `&` to continue, `!` comments, `;` between statements | done | `free-form` | Differs in a corner: [`free-form-long-line`](VARIANCES.md#free-form-long-line), [`free-form-blank-in-a-word`](VARIANCES.md#free-form-blank-in-a-word). |
| Names of up to 31 characters, with underscores, in either case | done | `long-names` |  |

### Fortran 90: Expressions

| Feature | Status | Probe | Note |
|---|---|---|---|
| Relational operators as symbols: `==`, `/=`, `<`, `<=`, `>`, `>=` | done | `relational-symbols` |  |
| Character constants in double quotes | done | `double-quotes` |  |
| Concatenation with an operand of assumed length, wherever a value may stand | done | `concatenation-assumed-length` |  |
| Binary, octal and hexadecimal constants in `DATA` | not yet | `boz-constants` |  |

### Fortran 90: Declarations

| Feature | Status | Probe | Note |
|---|---|---|---|
| Declarations with `::` and attributes: `DIMENSION`, `PARAMETER`, `SAVE`, `EXTERNAL`, `INTRINSIC` | done | `entity-declarations` |  |
| A first value given where a variable is declared | done | `initial-values` |  |
| Named constants that are arrays, `INTEGER, PARAMETER :: P(3) = (/ 2, 3, 5 /)`, of more than one dimension by `RESHAPE` | done | `constant-arrays` |  |
| `IMPLICIT NONE` | done | `implicit-none` |  |
| Kinds: `REAL(KIND=k)`, `SELECTED_REAL_KIND`, `SELECTED_INT_KIND`, `KIND`, and constants as `1.0_wp` | done | `kind-parameters` |  |
| `CHARACTER(LEN=n)` and `CHARACTER(n)` | done | `character-len` |  |
| Text of a local whose length is worked out as the call begins, `CHARACTER(LEN=LEN(S))` | done | `automatic-text` |  |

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
| A `DO` with no control, which `EXIT` leaves | done | `do-forever` |  |
| Names on `DO`, `IF` and `SELECT CASE`, and `EXIT` or `CYCLE` of a named loop | done | `named-constructs` |  |
| `SELECT CASE` on an integer, with lists, ranges and `CASE DEFAULT` | done | `select-case` |  |
| `SELECT CASE` on a character value or a logical | done | `select-case-character` |  |
| A `DO` that names a label, ended by an `END DO` that has it | done | `end-labels` |  |

### Fortran 90: Arrays

| Feature | Status | Probe | Note |
|---|---|---|---|
| Assignment of whole arrays, and arithmetic on them element by element | done | `whole-array` |  |
| Array sections, with a step | done | `array-sections` |  |
| An array section passed to a procedure, where it lies or as a copy brought back | done | `section-arguments` |  |
| Array constructors, `(/ ... /)` | done | `array-constructors` |  |
| Implied `DO` loops in an array constructor | done | `array-constructor-do` |  |
| Intrinsic functions applied to an array, element by element | done | `elemental-intrinsics` |  |
| `WHERE`, as a statement and as a block with `ELSEWHERE` | done | `where` |  |
| Vector subscripts, an array of places as a subscript | done | `vector-subscripts` |  |
| Automatic arrays, a local array sized by an argument | done | `automatic-arrays` |  |
| Allocatable arrays of a routine, with `ALLOCATE`, `DEALLOCATE` and `STAT=` | done | `allocatable-local` | On a descriptor; `docs/design/language-90.md` has how. |
| `ALLOCATED`, asking whether an array is allocated | done | `allocated` |  |
| Allocatable arrays that are saved | done | `allocatable-saved` |  |
| Arguments of assumed shape, `A(:,:)`, with an explicit interface | not yet | `assumed-shape` |  |
| Functions that give an array | not yet | `array-functions` |  |
| `SIZE`, `SHAPE`, `LBOUND` and `UBOUND` | done | `array-inquiry` |  |
| `MAXVAL`, `MINVAL`, `MAXLOC` and `MINLOC` of an array of one dimension | done | `maxloc-maxval` |  |
| `SUM` and `PRODUCT` | done | `sum-product` |  |
| `DOT_PRODUCT`, `MATMUL` and `TRANSPOSE` | done | `dot-matmul` |  |
| `RESHAPE` | in part | `reshape` | Without `PAD=` and `ORDER=`. |
| `ANY`, `ALL` and `COUNT` | done | `any-all-count` |  |
| `MERGE`, one of two values by a condition | in part | `merge` | Of numbers and of logical values; not of text. |
| `PACK`, `UNPACK`, `SPREAD`, `CSHIFT` and `EOSHIFT` | not yet | `pack-merge` |  |
| `TRANSFER`, storage read as another type | in part | `transfer` | With its size given, in an assignment over arrays and as an argument, and of one number read as another; not yet with no size of an array, nor of text. |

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
| Internal procedures that use the variables of the unit they stand in | in part | `host-association` | Not one that is passed as an argument, nor an allocatable array or an array whose bounds name a variable of the unit. |
| `RECURSIVE` subroutines | done | `recursive` | Differs in a corner: [`stack-recursive-large-array`](VARIANCES.md#stack-recursive-large-array). |
| `RESULT`, a name for what a function gives | done | `result-clause` |  |
| `RECURSIVE` functions | done | `recursive-function` |  |
| `INTENT(IN)`, `INTENT(OUT)` and `INTENT(INOUT)` | done | `intent` |  |
| `OPTIONAL` arguments and `PRESENT` | not yet | `optional-arguments` |  |
| Arguments given by name | in part | `keyword-arguments` | For the subroutines of the language, `DATE_AND_TIME`, `SYSTEM_CLOCK` and `CPU_TIME`; not yet for a procedure of the program, which wants its interface told. |
| `INTERFACE` blocks that describe a procedure of another unit | not yet | `interface-blocks` |  |
| Generic names: one name for several procedures of a module, chosen by the arguments | done | `generic-interfaces` |  |
| Operators and assignment defined for a type, `INTERFACE OPERATOR` and `ASSIGNMENT` | not yet | `operator-overloading` |  |

### Fortran 90: Modules

| Feature | Status | Probe | Note |
|---|---|---|---|
| Modules that hold named constants, and `USE` | done | `module-constants` | Differs in a corner: [`module-of-one-name-in-two-projects`](VARIANCES.md#module-of-one-name-in-two-projects). |
| Modules that hold procedures, after `CONTAINS` | done | `module-procedures` |  |
| Modules that hold variables, allocatable arrays among them, shared by what uses them | not yet | `module-variables` |  |
| `USE` with `ONLY` and with names changed, `=>` | done | `use-only-rename` |  |
| `PUBLIC` and `PRIVATE` | not yet | `public-private` |  |

### Fortran 90: Input and output

| Feature | Status | Probe | Note |
|---|---|---|---|
| `NAMELIST` | not yet | `namelist` |  |
| Input and output that does not end the record, `ADVANCE='NO'` | done | `non-advancing` |  |
| The edit descriptors `B`, `O`, `Z`, `ES` and `EN` | done | `new-edit-descriptors` | Differs in a corner: [`io-en-near-a-power-of-ten`](VARIANCES.md#io-en-near-a-power-of-ten), [`io-z-of-64-bits-no-digits`](VARIANCES.md#io-z-of-64-bits-no-digits). |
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
| A function that rounds, given the kind of what it gives: `NINT(X, KIND=k)`, and `FLOOR`, `CEILING`, `AINT`, `ANINT` | in part | `rounding-kind` | `FLOOR` and `CEILING` give a whole number of the default kind; of 64 bits not yet. |
| `MODULO` | not yet | `modulo` |  |
| Text: `TRIM`, `ADJUSTL`, `ADJUSTR`, `REPEAT`, `SCAN`, `VERIFY`, `ACHAR`, `IACHAR`, and `INDEX` from the back | in part | `character-functions` | All but `REPEAT`, whose length its arguments give, as a function's of the program's own will. |
| `LEN_TRIM` | done | `len-trim` |  |
| Bits: `IAND`, `IOR`, `IEOR`, `NOT` and `ISHFT` | done | `bit-functions` |  |
| Bits tested, set, cleared, taken and moved: `BTEST`, `IBSET`, `IBCLR`, `IBITS`, `ISHFTC`, `MVBITS`, `BIT_SIZE` | done | `bit-fields` |  |
| `DATE_AND_TIME` | done | `date-and-time` |  |
| `SYSTEM_CLOCK` | done | `system-clock` | Differs in a corner: [`system-clock-step`](VARIANCES.md#system-clock-step). |
| `RANDOM_NUMBER` and `RANDOM_SEED` | done | `random-number` | Differs in a corner: [`random-seed-byte-order`](VARIANCES.md#random-seed-byte-order). |

## Extensions to Fortran 90 in wide use

### Extensions to Fortran 90 in wide use: Source form

| Feature | Status | Probe | Note |
|---|---|---|---|
| A character constant cut in two with no ampersand where it goes on | done | `continued-constant-no-ampersand` |  |

### Extensions to Fortran 90 in wide use: Intrinsic procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| `MAX`, `MIN` and `MOD` of whole numbers of two sizes or reals of two precisions | done | `extremes-of-two-kinds` |  |

## Fortran 95

### Fortran 95: Arrays

| Feature | Status | Probe | Note |
|---|---|---|---|
| `FORALL`, as a statement and as a block | not yet | `forall` |  |
| `ELSEWHERE` with a mask of its own | done | `elsewhere-mask` |  |
| An allocatable array of a routine given back when the routine is left | done | `automatic-deallocation` |  |
| `MAXLOC` and `MINLOC` along a dimension of an array of several, and with `MASK=` | done | `maxloc-dim` |  |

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
| Allocatable components, arguments and function results, and an assignment that allocates | in part | `allocatable-components` | An assignment that allocates; not yet components, arguments or function results. |
| `ERRMSG=` in `ALLOCATE` and `DEALLOCATE` | done | `errmsg` |  |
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
| A function in the list of a `READ` or `WRITE` that itself reads or writes a character variable | done | `statement-inside-statement` |  |

### Fortran 2003: Intrinsic procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| `GET_COMMAND_ARGUMENT`, `COMMAND_ARGUMENT_COUNT` and `GET_ENVIRONMENT_VARIABLE` | not yet | `command-line` |  |

### Fortran 2003: Declarations

| Feature | Status | Probe | Note |
|---|---|---|---|
| `ENUM`, `PROTECTED`, `VOLATILE`, `IMPORT` and `ASYNCHRONOUS` | not yet | `enum-protected` |  |
| A function of the language in a constant expression, `SIN ( 0.5D0 )` in a `PARAMETER` | in part | `constant-functions` | Those that are rounded correctly, the sine and the cosine in both precisions among them; `SQRT`, `ABS`, `MAX`, `MIN`, `FLOOR`, `CEILING` and the conversions. Not yet the others. |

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
| `CONTIGUOUS`, and arrays of up to fifteen dimensions | in part | `contiguous` | Arrays of up to fifteen dimensions; not yet the `CONTIGUOUS` attribute. |

### Fortran 2008: Intrinsic procedures

| Feature | Status | Probe | Note |
|---|---|---|---|
| `ERF` and `ERFC`, the error function and its complement | done | `error-function` |  |
| `GAMMA`, the gamma function | done | `gamma-function` |  |
| `LOG_GAMMA`, the logarithm of the size of the gamma function | done | `log-gamma-function` |  |
| `NORM2`, `HYPOT`, the Bessel functions, `BGE` and the bit shifts, `FINDLOC`, `STORAGE_SIZE` | not yet | `new-intrinsics-2008` |  |

### Fortran 2008: Input and output

| Feature | Status | Probe | Note |
|---|---|---|---|
| `NEWUNIT=` | not yet | `newunit` |  |
| `G0` editing, and a group of a format repeated without limit | done | `g0-editing` | Differs in a corner: [`io-g0-more-digits-than-single`](VARIANCES.md#io-g0-more-digits-than-single). |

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

## Beside the language

What Fortrania gives that no standard of the language asks for. All of it
is built; each row links to the heading of `docs/design` that has it, and
what is planned of the kind is in [`PLANNED.md`](PLANNED.md).

### Beside the language: what is translated, and when

| What | In short | The design has it under |
|---|---|---|
| A settings file | A JSON file, with comments, names the sources of a translation, how they are translated and where to; several files make one project | [*What is translated is set out in settings files, and the project is its own*](docs/design/translation.md#what-is-translated-is-set-out-in-settings-files-and-the-project-is-its-own) |
| Sources by pattern | A source is the files its paths find, less what it ignores | [*A source's files are what its paths find, less what it ignores.*](docs/design/translation.md#a-sources-files-are-what-its-paths-find-less-what-it-ignores) |
| Sources that fetch themselves | A folder of sources may be downloaded from an address and held to a hash, the first time it is needed | [*A variable can say where to download the folder it names.*](docs/design/translation.md#a-variable-can-say-where-to-download-the-folder-it-names) |
| A routine for each platform | A source may hold one routine in several copies, and the library runs the one of the platform it is on | [*A source may take a routine from another platform's copy, and its library chooses which runs.*](docs/design/translation.md#a-source-may-take-a-routine-from-another-platforms-copy-and-its-library-chooses-which-runs) |
| Projects translated apart | A project that calls into another needs that one's summary, not its sources | [*A project is translated apart by the summaries of those it calls into*](docs/design/translation.md#a-project-is-translated-apart-by-the-summaries-of-those-it-calls-into) |
| The command | `fortrania translate csharp`, a .NET tool, for a translation run by hand or by a script | [*The command is `fortrania`, and its first word what to do*](docs/design/tooling.md#the-command-is-fortrania-and-its-first-word-what-to-do) |
| Translation as a project builds | A project that references the build package translates its FORTRAN as it builds, and only when what it was made from changed | [*A project translates its FORTRAN as it builds*](docs/design/tooling.md#a-project-translates-its-fortran-as-it-builds) |
| Nothing rewritten that did not change | A file is left alone where it already is what the translation makes of it, so a build compiles only what moved | [*A file is written where it is not already what the translation makes of it.*](docs/design/translation.md#a-file-is-written-where-it-is-not-already-what-the-translation-makes-of-it) |
| Plugins | What a translation does besides translating is a plugin's, which takes part before and after each stage | [*What a translation does beyond translating is a plugin's.*](docs/design/translation.md#what-a-translation-does-beyond-translating-is-a-plugins) |
| Both forms of source, and the conditions of the C preprocessor | Fixed and free form by the file's name or the settings; `#if` and its kin choose the lines that are read | [*The conditions of the C preprocessor say which lines of a file are read.*](docs/design/source.md#the-conditions-of-the-c-preprocessor-say-which-lines-of-a-file-are-read) |

### Beside the language: the code that is written

| What | In short | The design has it under |
|---|---|---|
| One class a library, one file a program unit | The code reads as the FORTRAN does, procedure by procedure | [*A library is one class, and a program unit one file of it.*](docs/design/emitted-code.md#a-library-is-one-class-and-a-program-unit-one-file-of-it) |
| The comments of the source | Carried into the code, where they stand | [*The source's comments are carried, where they stand.*](docs/design/translation.md#the-sources-comments-are-carried-where-they-stand) |
| A convention for what a procedure looks like | Names, the order of arguments and what a function gives are a convention that can be replaced; one follows another translator's, so code written against that one's output finds what it expects | [*What a procedure looks like from outside is a convention, and can be replaced.*](docs/design/emitted-code.md#what-a-procedure-looks-like-from-outside-is-a-convention-and-can-be-replaced) |
| How much stack a procedure takes | Said for each procedure by the translation | [*A translation says how much stack each procedure can take.*](docs/design/memory.md#a-translation-says-how-much-stack-each-procedure-can-take) |
| Settings for what is written | Constants of text kept in one block, loops over arrays done at once, and whether two arguments may be one storage | [*What is translated is set out in settings files, and the project is its own*](docs/design/translation.md#what-is-translated-is-set-out-in-settings-files-and-the-project-is-its-own) |

### Beside the language: a program and its host

| What | In short | The design has it under |
|---|---|---|
| A context | What a program keeps, its common blocks and its files belong to a context; two contexts are two programs side by side in one process | [*A context makes a library the first time it is asked for it, and knows no other.*](docs/design/runtime.md#a-context-makes-a-library-the-first-time-it-is-asked-for-it-and-knows-no-other) |
| One object of options | What a host decides for a program: its clock, its command line, where buffers lie | [*What a host decides for a program is one object.*](docs/design/runtime.md#what-a-host-decides-for-a-program-is-one-object) |
| One heap, the host's if it gives one | All of a context's memory comes from one heap, counted by what it is for | [*A context's memory comes from one heap.*](docs/design/memory.md#a-contexts-memory-comes-from-one-heap) |
| Where working buffers lie | On the stack, in the context, or as the size says | [*Where a method keeps its local buffers is the context's to say.*](docs/design/memory.md#where-a-method-keeps-its-local-buffers-is-the-contexts-to-say) |
| `STOP` and failures as exceptions | A program that ends, or fails, hands its host one kind of exception and does not end the process | [*What a running program hands its host is one kind of exception, and what a host does wrong is the platform's.*](docs/design/runtime.md#what-a-running-program-hands-its-host-is-one-kind-of-exception-and-what-a-host-does-wrong-is-the-platforms) |
| `PAUSE` as an event | The context tells whoever listens, and the program goes on where the answer is to | [*At a `PAUSE` the context tells whoever listens, and the program goes on only where the answer is to.*](docs/design/runtime.md#at-a-pause-the-context-tells-whoever-listens-and-the-program-goes-on-only-where-the-answer-is-to) |
| The command line, the environment and the clock | Supplied by the context, which a host may give others than the process has | [*What a program takes from its compiler's library, the context supplies.*](docs/design/runtime.md#what-a-program-takes-from-its-compilers-library-the-context-supplies) |
| A host's container | The objects of the runtime fit dependency injection as they are | [*They fit a host's container as they are, by its usual lifetimes.*](docs/design/runtime.md#they-fit-a-hosts-container-as-they-are-by-its-usual-lifetimes) |
| Threads | One context serves one caller at a time; what may be shared between contexts is said | [*What several threads may do at once is one boundary.*](docs/design/runtime.md#what-several-threads-may-do-at-once-is-one-boundary) |

### Beside the language: files

| What | In short | The design has it under |
|---|---|---|
| Providers and rules | A file name goes to the provider a rule names: the disk, memory, a stream, the console, or none | [*A file name goes to the provider a rule names, and a stream can be given a name.*](docs/design/files.md#a-file-name-goes-to-the-provider-a-rule-names-and-a-stream-can-be-given-a-name) |
| Files in memory | A program's files may be memory alone, and a host may put a file there before the program runs and take it after | [*A file a host mounts is the host's.*](docs/design/files-in-memory.md#a-file-a-host-mounts-is-the-hosts) |
| Streams | A host's stream is a file to the program, under a name | [*A stream a host mounts is the host's too.*](docs/design/files-in-memory.md#a-stream-a-host-mounts-is-the-hosts-too) |
| Snapshots | A file on disk may be held in memory while it is read | [*A file on disk may be held in memory while it is read, as a snapshot or mapped.*](docs/design/files-in-memory.md#a-file-on-disk-may-be-held-in-memory-while-it-is-read-as-a-snapshot-or-mapped) |
| A program run on real files without changing them | It reads and writes, and nothing reaches the disk | [*Under `CopyOnWrite` a program reads and writes, and nothing it does reaches the disk.*](docs/design/files-in-memory.md#under-copyonwrite-a-program-reads-and-writes-and-nothing-it-does-reaches-the-disk) |
| What a program may do to the disk | Read, or write as well, by a setting of its own | [*What a program may do to a file on disk is a setting of its own.*](docs/design/files-in-memory.md#what-a-program-may-do-to-a-file-on-disk-is-a-setting-of-its-own) |
| A host told of a file | When a unit is closed the host is told, and has the file to read | [*A host is told when a unit is closed, and has the file to read.*](docs/design/files.md#a-host-is-told-when-a-unit-is-closed-and-has-the-file-to-read) |
| Files of the other byte order | Unformatted files written on a machine of the other byte order are read, and written | [*An unformatted file of the other byte order is read and written.*](docs/design/input-output.md#an-unformatted-file-of-the-other-byte-order-is-read-and-written) |
| The screen and the keyboard | Units 6, 0 and 5, which a host may give a writer and a reader of its own | [*The screen and the keyboard are units 6, 0 and 5 until a file is opened on them, and are asked for as any file is.*](docs/design/input-output.md#the-screen-and-the-keyboard-are-units-6-0-and-5-until-a-file-is-opened-on-them-and-are-asked-for-as-any-file-is) |

### Beside the language: what it is held against

| What | In short | The design has it under |
|---|---|---|
| The reference compiler's digits | Numbers are written, read and laid out as the reference compiler's library does, so a translated program prints what the compiled one prints | [*List-directed output is laid out as the reference compiler lays it out.*](docs/design/input-output.md#list-directed-output-is-laid-out-as-the-reference-compiler-lays-it-out) |
| A validation suite of the language | A tool sets a translation of a suite of programs against the reference compiler's builds of them | [*`tools/conformance` sets a translation against the reference compiler.*](docs/design/tooling.md#toolsconformance-sets-a-translation-against-the-reference-compiler) |
| Timings before a change for speed | A tool measures the runtime and the forms the translator could write | `tools/trials`, and the measurements beside each choice |

## Optimization

What of a program the runtime works out over many elements at once, and
in which arithmetic. The code a program wrote keeps its order, always.
What is handed to the kernel by name is taken at a level, which a
process chooses by `FORTRANIA_KernelArithmeticAccuracy`: `Basic` gives
the textbook's bits, as the reference compiler without optimization
does; each level above it is fused arithmetic, Fortrania's choice of
what is joined into one rounding and in what order, held to a level of
nearness; a level gives one result on every machine within one
version. Both, the rule
between them, and what
compilers were measured to do are in
[`docs/planned/optimization.md`](docs/planned/optimization.md); what is
built is in [`docs/design/optimization.md`](docs/design/optimization.md)
and [`docs/design/fused-arithmetic.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/fused-arithmetic.md).

- **SIMD**: whether the pattern is worked out with the processor's
  vectors, under strict arithmetic, by the runtime's kernel or by the
  platform's own routines over spans; elsewhere it is loops of one
  element at a time, with the same bits.
- **Fused**: whether fused arithmetic has its own routine for it; not
  applicable where nothing is rounded twice or summed, so fusing has
  nothing to change.
- Each cell is **done**, **in part**, **not yet** or **not applicable**.
  This table is written by hand, and changed in the pull request that
  builds what it says.

| Pattern | Where it is met | SIMD | Fused | Note |
|---|---|---|---|---|
| A product of matrices | `MATMUL` of reals and integers: arrays, sections with a step or without, and expressions | done | done | The kernel's: [*`MATMUL` of arrays and sections is the kernel's*](docs/design/optimization.md#matmul-of-arrays-and-sections-is-the-kernels); fused: [*Fused arithmetic rounds a product and its sum once, and takes a long sum in parts*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/fused-arithmetic.md#fused-arithmetic-rounds-a-product-and-its-sum-once-and-takes-a-long-sum-in-parts) |
| A sum over all elements | `SUM`, `PRODUCT` and `DOT_PRODUCT` of reals; a running sum | not yet | not yet | |
| A sum, in the loops of the basic linear algebra routines in the libraries translated | a dot product, a norm, a sum of absolute values | not yet | not yet | |
| Each element by itself | `A = B + C * D`; `ABS`, `SIGN`, `MIN` and `MAX` of two, `INT`, `REAL`, `NINT`; `IAND`, `ISHFT`, `BTEST`; complex values by the formulas a single one is worked out by | not yet | not yet | Fused only for a product and a sum in one rounding; not applicable to the rest |
| A polynomial of each element | Horner's rule, element by element | not yet | not yet | |
| The loops of the basic linear algebra routines in the libraries translated | `Y = Y + A * X`, scaling, copying, swapping, rotating; the place of the largest; a product of a matrix and a vector, and a rank-one update, column by column; a triangular solve, column by column | not yet | not yet | Fused only for a product and a sum in one rounding; not applicable to the rest |
| Values moved, not computed | a fill, a copy, a zeroing; the copy of a section given to a procedure and back; `TRANSPOSE`, in blocks for the cache; `RESHAPE`, `SPREAD`, `CSHIFT`, `EOSHIFT`, `PACK`, `UNPACK` | in part | not applicable | A fill and a copy of a run of elements that lie together, by the platform's, where the setting for loops over arrays done at once has it: [*What is translated is set out in settings files, and the project is its own*](docs/design/translation.md#what-is-translated-is-set-out-in-settings-files-and-the-project-is-its-own) |
| A mask | `WHERE`, `MERGE` | not yet | not applicable | |
| Exact over all elements | `MAXVAL`, `MINVAL`, `MAXLOC`, `MINLOC`, the first of equals kept; `COUNT`, `ANY`, `ALL`; `SUM` and `PRODUCT` of integers, which wrap the same in any order | not yet | not applicable | `MAXVAL` given a not-a-number is to be settled when it is built |
| Elements apart | a section with a step, and an array as a subscript, by the processor's gathers and scatters | not yet | not applicable | Where a measurement shows they pay |
| Text | `INDEX`, `SCAN`, `VERIFY`; comparison with blanks after the shorter; `LEN_TRIM`, a search from the end; `ADJUSTL`, `ADJUSTR` | done | not applicable | By the platform's searches over spans |
| Input and output | the bytes of a file of the other byte order turned; many numbers to and from text | in part | not applicable | The bytes turned by the platform's, over a whole record; numbers one at a time |

Not planned: the mathematical functions over many elements at once,
which would keep the bits only were the single ones the runtime's too,
and they are the system's, as the reference compiler's are; and
`RANDOM_NUMBER`, whose generator is one stream, a value after another.
