# Fortran 90, construct by construct

How each construct of Fortran 90 is written, most of them as the FORTRAN 77
they stand for before anything else looks at the unit. One of the parts of
the design, which [`DESIGN.md`](../../DESIGN.md) lists.

## Small forms of later Fortran are taken where they are simple and change nothing

Libraries written in FORTRAN 77 have been touched since with a few forms of
Fortran 90, and a file that has one is otherwise refused whole. A form is
taken where two things hold: no program of FORTRAN 77 means something else
by it, and it comes to what the translator already writes. The source is
then translated as its authors publish it, which is worth more than a copy
edited back. What does not meet both waits for the stage of that language.

- **A first value given where a variable is declared may be worked out
  with the language's functions**, `CHARACTER :: TAB = ACHAR ( 9 )`: the
  unit refers to them there as it does in a statement, and the value is
  worked out when translating as that of a named constant is, by the
  functions that are worked out so. One of any other function is
  refused, as it is in a constant.
- **A name the language supplies is the language's function, whatever
  the program has by that name**, unless the unit says `EXTERNAL`: so
  the standard has it, and so the reference compiler and the second one
  do. A program of FORTRAN 77 may have an `ERF` of its own, written when
  the language had none, and reference it with no declaration; a later
  Fortran's `ERF` is then what is called, and the program's is not.
  - **The unit is warned**, with both ways out: `EXTERNAL` for the
    procedure, `INTRINSIC` to say the function is meant. Only a name
    that came after FORTRAN 77 is warned of, since only there could the
    program have meant its own without saying so.
  - **Trade-off taken**: such a program computes with the library's
    function where its authors computed with theirs, and may differ in
    the last digits. It is what the program does under any compiler of
    today, which is what a translation is compared with.
- **`EXIT` and `CYCLE`** belong to the innermost loop they are in, and
  are jumps to a label, as every other jump is written: an `EXIT` to
  one after the loop, a `CYCLE` to one at the end of its body, from
  where the loop steps on. A label is written for a loop that has the
  statement and for no other. The loop's variable keeps the value it
  had, as the language has it.
- **A block may have a name**: `NAME: DO`, and the same before a block
  `IF` and a `SELECT CASE`.
  - **`EXIT NAME` and `CYCLE NAME` are of the loop that has the name**,
    which may be one around the innermost. They are the same jumps, to
    the labels of that loop, so leaving two loops at once costs no flag
    and no test.
  - **The name is taken off before the statement is read**: off the
    front of the one that opens the block, and off the end of those that
    may give it again, `END DO NAME`, `ELSE NAME`, `CASE ( 1 ) NAME` and
    their like. With the blanks gone the name is one word with the
    keyword before it, and no statement that begins and ends so is
    anything else.
  - **The names are checked as the language has them**: a named block is
    closed by its name and no other block by any, and a statement inside
    that gives a name gives that of its block.
  - **Only a loop keeps its name** past the reading of the source, since
    nothing refers to an `IF` or a `SELECT CASE` by name.
- **A `DO` with no control** repeats until something leaves it, and is
  read as a `DO WHILE` of a condition that always holds: `DO` alone,
  `DO 10` that names the statement it ends at, and `DO10` as fixed form
  joins the two. No statement of FORTRAN 77 is the word alone, nor the
  word and a label alone.
- **`CHARACTER(8)` and `CHARACTER(LEN=8)`** say what `CHARACTER*8` says.
  In FORTRAN 77 a name stands between the word and a parenthesis, so
  neither can be taken for the other.
- **`END SUBROUTINE`, `END FUNCTION` and `END PROGRAM`**, with the
  unit's name or without, are `END`.
- **Attributes after the type and two colons before the names**,
  `INTEGER, INTENT(IN) :: K, LDA`. The two colons are what tells such a
  declaration, and no statement of FORTRAN 77 has them outside
  parentheses, so one is told before an equals sign in it is taken for
  an assignment. Each attribute taken says what a statement of FORTRAN
  77 says, and is given to the symbol table as that statement would be:
  `DIMENSION`, for the names that give no bounds of their own;
  `EXTERNAL`; `SAVE`; and `PARAMETER`, with a value after each name.
  `INTENT` is read and not used: what a procedure reads and writes
  through its arguments is worked out, and is not taken on a
  declaration's word. `EXTERNAL`, `INTRINSIC` may have the two colons
  with no type. `ALLOCATABLE` is taken for an array of a routine, as
  said further on. Not taken: `POINTER`, `TARGET` and
  `OPTIONAL`, which are of the next language whole.
- **A first value given where a name is declared**, `INTEGER :: K = 0`,
  is what a `DATA` statement of the name gives, with the `SAVE` the
  language gives every name so given a value: the name keeps it from
  one call to the next. An array written out gives its values one after
  another, as `DATA` fills an array in the order its elements lie, and
  a single value given an array is every element's,
  `INTEGER :: Z(2,3) = 7`. `RESHAPE` of an array written out gives the
  values of that array, which lie in that order already; with `PAD=` or
  `ORDER=` it is refused by name for now. An allocatable array given one
  is refused, as the language refuses it.
- **`RECURSIVE` before `SUBROUTINE`**, and the subroutine may call
  itself. A routine on a chain of calls that comes back to itself has
  no place in the arena and keeps its buffers on the stack, `memory.md`,
  [*Where a method keeps its local buffers is the context's to say*][],
  so two calls of it that are both running have each their own, and
  what the routine keeps between calls is one for both, as the language
  has it. What is too large for the stack is a frame each call takes:
  `memory.md`, [*A call that needs buffers of its own takes a frame*][].
  It may pass itself to a procedure that calls it back.
  A subroutine that calls itself without the word is refused as
  before.
- **`RESULT` after the arguments of a function** names the variable
  that holds what it gives, which the function's own name otherwise
  is. The type before `FUNCTION` is then the result's, and the
  function's own name stands for the function. An `ENTRY` in such a
  function is refused for now.
- **`RECURSIVE` before a function**, with a type before or after the
  word or none, and the function may call itself, as a subroutine may,
  by its own name with arguments. That needs `RESULT`: without it the
  name is the result, and the language reads it so, as the reference
  compiler does.
- **A local array whose size an argument gives**, `DOUBLE PRECISION
  W(N)` where `N` is a dummy argument and `W` is not: an automatic
  array, which FORTRAN 77 has only for dummy arguments. Its bounds are
  worked out as the call begins, and it is a frame of the context's
  arena of frames of that size, let go of as the call returns:
  `memory.md`, [*A call that needs buffers of its own takes a frame*][].
  One that fits what the call may still take of the stack is on the
  stack, and every one in a context that chose the stack for
  everything: `memory.md`, [*One call takes a page of the stack for its
  buffers and no more*][]. A dimension whose upper
  bound is below its lower has no elements, and then neither has the
  array. It is indexed as a dummy array with such bounds is, and passed
  on as any array. A procedure that has buffers of a known size beside
  it keeps its place in the arena for those: its entry, its core and
  its opener are as they were, and the core lets go of the frames that
  the body takes. One that is kept between calls, given a value by
  `DATA`, in a common block or sharing storage is refused, as the
  language refuses it.
- **Text of a local whose length is worked out as the call begins**,
  `CHARACTER ( LEN = LEN ( S ) ) T`, is automatic as such an array is,
  and is a frame in the same way, an array of it or one value. The
  length is put in a variable of its own as the call begins, so that
  what it was worked out from may change after without changing it, and
  everything that asks the length of the text reads that variable, as it
  reads the length a caller passes for a dummy argument. A length that
  comes to less than nothing is nothing. One kept between calls or in
  shared storage is refused, as the language refuses it.
- **A named constant as a part of a complex constant**, `(ZERO, ONE)`,
  which Fortran 2003 allows. Two names in parentheses with a comma
  between them are nothing in FORTRAN 77. That each is a named constant
  that is a number is seen when the constant is typed.
- **An exclamation mark begins a comment** wherever it is the first
  thing on a line, but in column 6, and after a statement to the end of
  its line. Not in a character constant, and not among the characters
  after a count and an `H`, where it is text. A comment after a
  statement is kept with the statement's other comments.
- **A name that begins with E or D directly after a length**, `REAL*8
  E1`, is no extension, and is here because the same reading of the
  source gives it: blanks mean nothing, so the lexer reads `8E1`, a
  number, and the parser takes it apart again into the length and the
  name.
- **A few functions of Fortran 90**: `LEN_TRIM`, `CEILING`, `FLOOR`,
  `EXPONENT`, and those that ask about a numeric type, `HUGE`, `TINY`,
  `EPSILON`, `RADIX`, `DIGITS`, `MINEXPONENT` and `MAXEXPONENT`. One
  that asks about a type does not evaluate its argument, which may be a
  whole array, and its answer is a constant: it may stand in a
  `PARAMETER` statement or in a bound, and is written as a literal.
- **A function that rounds may be given the kind of what it gives**,
  `NINT ( X, KIND = 8 )`, by name or as a second argument. It is written
  as the function of FORTRAN 77 where the kind is the default one.
  `NINT` to a whole number of 64 bits is the value rounded as a real and
  then converted, so that it is not first cut to 32 bits; `AINT` and
  `ANINT` to a real of another kind convert first and round in that
  kind. `FLOOR` and `CEILING` to a whole number of 64 bits are refused
  for now.
- **`CHAR` and `ACHAR` of a constant are a constant**, so that
  `CHARACTER, PARAMETER :: TAB = CHAR ( 9 )` names one. The place is one
  of ASCII's, 0 to 127; another has no constant.
- **The two parts of a complex value need not be of one type**, `CMPLX (
  N, 0.0D0, KIND = 8 )`: each is converted to the precision of what is
  made.
- **`BIT_SIZE` is a number known when translating**, 32 or 64 by the
  kind of its argument and of that kind itself, as the functions that
  ask about a type are.
- **The functions over the bits of a whole number are the runtime's**:
  `BTEST`, `IBSET`, `IBCLR`, `IBITS` and `ISHFTC`, each with a form for
  a number of 32 bits and one for 64, which give a number of that size.
  A place, a length and a count are whole numbers of the default size to
  the runtime, whatever they are written as. `MVBITS` is one of the
  language's own subroutines, called with its arguments by place or by
  name; it reads its run of bits before it stores, so that the two
  numbers may be one variable. It takes whole numbers of 32 bits for
  now. A place or a length the language does not allow is not looked
  for: it gives what the processor's shift does, as a compiled program
  does.
- **`GAMMA` and `LOG_GAMMA` of Fortran 2008 are the numerics
  library's, rounded correctly in both precisions**: the number the
  type holds that is nearest the true value, for every number, ported
  from the CORE-MATH project. The platform has neither. `LOG_GAMMA` is
  the logarithm of the size of gamma, as the language has it.
  - **One result at every level of accuracy and on every system**, so
    the runtime's takes no context, as those of `ERF` in single
    precision do.
  - **Of a constant it is worked out as the program is translated**, by
    the same routine, in either precision, and written with the
    expression beside it. Where a function has no number to give, at
    nothing and at a whole number below it, and for `GAMMA` past the
    largest number, it is no constant.
  - **It is not the reference compiler's last digit**, which is its
    system's library's: `VARIANCES.md` has the rows.
- **`ERF` and `ERFC` of Fortran 2008 are the library's own**, which the
  platform does not have: routines ported to the bit from a C library in
  long use, with the same result on every system.
  - **In double precision there is one routine.**
  - **In single precision the context's level of accuracy chooses
    between two.** At the first level it is that C library's routine for
    single precision, every step taken in it, which is what the reference
    compiler's program gets on the system the library is of. At every
    level above it is the function in double precision converted, which
    is the nearest single-precision value. The level is the context's as
    the program runs, so the choice is made in the runtime and the
    translated code gives the context with the number.
  - **A program's output can be held to the reference compiler's, to the
    bit**, where that compiler's program ran on the system the routines
    are ported from: the tests hold one so.
- **`MAX`, `MIN` and `MOD` take numbers of two kinds**, whole numbers
  of two sizes or reals of two precisions, and give the wider: `MIN ( D,
  1.0 )`. The language asks for one kind; compilers in wide use take
  both, and programs lean on it. A whole number beside a real is still
  refused, and so are the other functions of two arguments.
- **A comma may follow the control list**, `WRITE ( *, 100 ), A, B`,
  and `READ` the same: an old extension no standard has, with a list
  after it.
- **Two extensions in wide use are taken**: `IMAG`, the imaginary part
  under a shorter name, and `COMPLEX ( X, Y )`, a complex value of the
  precision of its parts, of double precision where either is.
- **The functions of Fortran 90 over text**: `TRIM`, `ADJUSTL`,
  `ADJUSTR`, `ACHAR`, `IACHAR`, `SCAN`, `VERIFY`, and a third argument
  of `INDEX`, `SCAN` and `VERIFY`, given by its place, that has them
  search from the back. A character value is an address and a length,
  so what is a part of the argument is given as that part, and nothing
  is copied:
  - `TRIM` is its argument with a shorter length.
  - `ADJUSTL` is its argument from its first character that is not a
    blank, wherever the blanks it would end in do not count: assigned,
    which pads a value with blanks, as in `S = ADJUSTL(S)`; compared,
    which takes the shorter of two as followed by blanks; and trimmed,
    `TRIM(ADJUSTL(S))`. Elsewhere it and `ADJUSTR` move the value into
    a place of the method's as long as it, which is to be known when
    translating.
  - The length is known only once the runtime has looked at the value,
    which stores it in a local of the method that is read after the
    address, as a concatenation's is; `LEN` of either is worked out
    without making the value.
  - `CHAR` and `ACHAR` are the character's place in a table of every
    byte the runtime keeps in the image, and store nothing.

  An assignment whose value overlaps its target, as `S = ADJUSTL(S)`'s
  does, is what Fortran 90 allows and FORTRAN 77 did not, and `Assign`
  copies it right, reading before it stores. A value of no length is
  found by `INDEX` at the front, or from the back after the end, as the
  standard has it. `REPEAT`, whose length its arguments give, waits for
  a function of the program's own that gives such text.
- **A name that is such a function and a procedure of the translation
  both is the language's function, and the unit is warned.** Here a program
  of FORTRAN 77 could mean something else: it may have a `FLOOR` of its
  own and reference it with no declaration, since its language has no
  function of that name. A unit that does is told to declare the name
  `EXTERNAL` or `INTRINSIC`. The same holds for every function here that
  FORTRAN 77 does not have, the bit functions and the names of double
  precision complex among them. A name declared as an array or a
  variable was never in question.

## A statement over arrays is written as the loops it stands for, before anything else looks at the unit

`Z(I:J, C) = Z(I:J, C) + Z(I:J, D)` is a `DO` over the elements, with a
variable made for it. It is done on the unit as it was parsed, once its
names are known, and the unit is then read again: so what checks a unit,
summarizes it and writes it meets only what FORTRAN 77 has, and nothing
after had to learn a new statement. The loops are those a programmer of
FORTRAN 77 would have written, and what is done for such loops is done for
these, a long fill or copy handed to the runtime among it. This is the first
part of arrays as Fortran 90 has them; `docs/planned/language-90.md`,
[*Arrays: what is still to build*][], has the rest.

- **What is taken**: an assignment whose left side is a whole array or
  a section of one, with subscripts that run by any step, backwards
  too. On the right, arrays and sections of as many dimensions, single
  values, operators, and the functions of the language that take one
  value and give one, each applied element by element.
- **`MERGE` is the choice written where it stands**: one of two values
  of one type by a condition, of numbers of every type and of logical
  values, single ones and, as any function applied element by element,
  arrays. No procedure is called, and only the value chosen is worked
  out, which the language leaves open. Of text, and with its arguments
  given by name, it is refused for now.
- **One question is asked of each array**, its element at a turn of the
  loops, and nothing else is known of it. An array answers from its
  bounds and a section from the subscripts it was written with. What
  brings its shape with it, later, is one more way to answer.
- **The loops run over the subscripts of what is stored to**, the first
  dimension innermost, as the elements lie. A subscript on the right is
  the loop's variable where the two sections begin alike, and the
  variable and a number where they begin a known distance apart, so
  that the common statement reads as the loop it is.
- **A section of one dimension is written as a substring is**, `S(1:N)`.
  It is parsed as a substring, as FORTRAN 77 has it, and read as a
  section where the name is an array's.
- **A single value is read once, before the loops**, unless it is
  plainly the same at every turn: an element, or what a function gives,
  goes into a variable made for it. The language has the right side
  worked out before anything is stored, and `A(K:L, M) = A(K, M) *
  Q(1, 1:N)` stores to the element it multiplies by at its first turn.
  A function is called once, as it is written once.
- **The array stored to may stand on the right where no turn reads what
  an earlier turn stored.** That is so where a single subscript of the
  two is known to differ; where every dimension that runs is written as
  the stored one's; and where one dimension runs, by ones, from no
  earlier than the stored one does. Anything else, and a statement
  between two arrays that share storage by `EQUIVALENCE`, is worked out
  through a copy first, below.
- **Shapes are set against each other when translating**, where they
  can be: two sections with as many elements whatever a variable in
  their subscripts is, `B(I-1:I, I-2:I)` being two by three, are seen
  to have them, and two that differ by a known number are refused.
  What cannot be told is left to the program, which is right or wrong
  as it is with the reference compiler.
- **A logical `IF` that holds such a statement becomes a block**, since
  the loops are several statements. A label on the statement is on the
  first of what it became.
- **A `WHERE` is the loops of each of its assignments, with a test
  around what is stored.** The mask is an array of logical values of the
  shape of what is stored to, and an element is stored where the mask
  holds for it: `WHERE ( A < 0.0 ) A = 0.0`, and the block with several
  assignments under one mask.
  - **Nothing is worked out for an element the mask leaves out.** The
    test stands around the whole assignment of a turn, so `WHERE ( X >
    0.0 ) Y = LOG ( X )` takes no logarithm of what is not above nothing.
  - **After `ELSEWHERE` the test is that no mask before it held**; an
    `ELSEWHERE` with a mask of its own, of Fortran 95, adds its mask to
    that, and a block may have several.
  - **The language has a mask worked out once, where it is reached.**
    Where no assignment of the block stores to what a mask reads, asking
    the mask at each turn gives the same, and that is what is written,
    with no memory taken. Where one may, by its name or by storage it
    shares, each mask is kept in a temporary array of logical values
    where it is reached, and read from there by a place the loops move
    on. `WHERE ( A > 0.0 ) A = -A` then tests the values `A` had.
  - **What is worked out before a statement is worked out whatever the
    mask says**: a function over arrays in a mask or in an assignment
    takes the whole of its array, as the language has it.
  - **A logical `IF` that holds a `WHERE` becomes a block**, as one that
    holds any statement over arrays does.
  - **One that stands where it is not written as loops is refused**, and
    never passed over, since its assignments would be lost without a
    word.
  - **Trade-off taken**: a mask is kept whenever an assignment stores to
    an array the mask names, though for many such blocks no element read
    is one stored before. Telling those apart is the question a copy of
    two sides that overlap already asks, and is left until a program is
    seen to spend its time there.
  - **Not taken yet**, and refused by name: a `WHERE` inside another, of
    Fortran 95; and any statement in one but an assignment to an array.
- **A condition worked out again and again is made a statement where it
  is reached**, when it has something worked out before it: a function
  over arrays, one given an array worked out, or text joined of a piece
  whose length is known only as the program runs.
  - **An `ELSE IF` with such a condition becomes an `ELSE` that holds a
    block `IF` of its own**, with the arms after it. What is worked out
    stands inside that `ELSE`, so it runs only when no arm before held,
    as the language has the condition looked at.
  - **A `DO WHILE` with such a condition becomes a loop with no
    condition** whose first statement leaves it where the condition
    does not hold. The condition is then a statement of the loop: it is
    worked out at each turn, a `CYCLE` comes back to it, and the memory
    it took is given back before the test.
- **The largest and the smallest of a section, and where they stand**,
  `MAXVAL`, `MINVAL`, `MAXLOC` and `MINLOC`, are functions of the
  runtime, wherever an expression may stand. The section is given as
  FORTRAN 77 gives part of an array to a procedure: its first element,
  how many it has, and how many elements of the array lie from one to
  the next, which is the leading dimension for a row and below nothing
  for a section that runs backwards. So the call is written where the
  function stood, in a condition as well, and nothing is read
  beforehand. What the runtime gives where the language leaves a choice
  is what the reference compiler's gives, measured: the first of
  several; the place none and the least number of the type for a
  section of no elements; and a value that is no number passed over
  unless all are. They are taken of an array or a section with one
  dimension that runs, `MAXLOC` and `MINLOC` with the dimension given,
  which makes the place a single number.
- **Every other function that gives one value from the elements of an
  array is worked out before the statement that has it**: `SUM`,
  `PRODUCT`, `DOT_PRODUCT`, `COUNT`, `ANY`, `ALL`, and `MAXVAL` and its
  like over more than one dimension, of an expression of arrays or with
  a mask. It is the loops over its argument that FORTRAN 77 writes, into
  a variable the statement then names, as a function of the program's
  given an array worked out is called before its statement.
  - The elements are taken in the order they lie, the first dimension
    innermost, so that a sum adds them as the reference compiler's
    program does and comes to the same bits.
  - A mask is a condition at each turn. `DOT_PRODUCT` is the sum of the
    products, the first taken as its conjugate where it is complex, and
    for logicals whether any two that stand together both hold.
  - With `DIM=`, along one dimension of an array of two, it gives an
    array of one: worked out into a temporary array, of which the
    statement reads a section, given back once the statement has run.
    `MAXLOC` and `MINLOC` with no dimension give the subscripts of the
    place, a temporary array of as many as the array has dimensions.
  - What the runtime gives where nothing is taken holds here too: 0 for
    a sum, 1 for a product, the least or the greatest number of the
    type, the place none, and a value that is no number passed over
    unless all are, the place then the first.
  - One inside another is worked out first, `MAXVAL ( MAXVAL ( A,
    DIM = 2 ), DIM = 1 )`. A logical `IF` whose statement has one
    becomes a block, so that it is worked out only where the condition
    holds.
- **A function that gives an array is worked out before the statement
  that has it the same way**: `MATMUL`, `TRANSPOSE` and `RESHAPE`, of
  arrays, sections, expressions of arrays and arrays written out. It
  fills a temporary array of the shape it gives, which the statement
  names whole as it would any array, and gives back once it has run. So
  what the statement stores to may be what the function was given,
  `A = TRANSPOSE ( A )`.
  - `MATMUL` adds the products along the dimension the two share from
    nothing, in the order the definition has. That is the reference
    compiler's where it writes the product in line, which it does for
    every one when told `-finline-matmul-limit=2147483647`; its library
    keeps to another, [*Where a result is one of
    several*](../../VARIANCES.md#where-a-result-is-one-of-several). Of
    logicals it is whether any two that stand together both hold. An
    array of one dimension is a row where it comes first, and a column
    where second.
    Where both are reals or integers, the runtime's kernel works the
    product out with the same bits: `optimization.md`, [*`MATMUL` of
    arrays and sections is the kernel's*][].
  - Where such a product is all a statement stores, to the whole of an
    array, the kernel works it out in that array, and no temporary
    array is taken: `C = MATMUL ( A, B )`. That holds only where no
    element could be stored before every one read has been, and the
    values are stored as they are: the product reads the array nowhere,
    the array shares storage with no other by `EQUIVALENCE`, and it has
    the product's type. An allocatable array is first allocated with
    the product's shape, as any assignment to one does. Any other
    array is stored to over its own shape, so that nothing is written
    past it; where its shape and the product's are both known when
    translating and differ, the translation says so. Every other
    statement goes by the temporary array.
  - `RESHAPE` lays the elements of what it is given, in the order they
    lie, over the shape it is given, as many as that holds. The shape is
    an array written out, or an array of one dimension whose size is
    known when translating. An array written out is its elements in
    that order already, and is what it gives as it is.
  - The temporary array is declared of one dimension, as every one is,
    and the statement reads each element at the place it lies, worked
    out from the extents. An extent not known when translating is kept
    in a variable first, which nothing after can change.
- **A section in a list that is read or written** is the implied `DO`
  over its elements that FORTRAN 77 writes. **An expression of arrays in
  a list that is written** is the implied `DO` over the shape of its
  first array, with the expression at one element as its item, text
  among them: `2 * A(1:4) + B`, `C(1:3) // '!'`. Nothing is stored, so
  what is read needs no copy; a single value is read before the
  statement, unless it names a variable of an implied `DO` of the list,
  which has no value before it. An expression in a list that is read is
  refused, as the language refuses it. A logical `IF` that holds such a
  statement becomes a block where it is made several.
- **A statement over arrays a labelled `DO` ends at** is the loops it
  stands for, the first with its label, so that a jump to the label runs
  the whole statement before the loop steps on; the loop then ends at a
  `CONTINUE` with no label after them. Two loops that end at one
  statement end there both.
- **An array worked out as an argument**, an expression of arrays, an
  array written out or what `TRANSFER` gives, is worked out into a
  temporary array before the call, element by element over the shape of
  its first array, and given back after it. The procedure has a copy, as
  the language has it. A function of the program's so given is called
  before the statement it stands in, wherever that is, and its value
  kept in a variable the statement names: the language has it called
  once where it is written once, and so a statement over arrays reads it
  once. A logical `IF` whose statement calls one becomes a block, so
  that it is called only where the condition holds. A call with labels
  to return to gives the temporary arrays back whichever way it ends:
  each label is reached through one made for it, past the largest a
  program can write, which gives them back and goes on to the label.
- **A temporary array is memory a statement takes and gives back.**
  Where a statement over arrays needs somewhere to keep values, a local
  array is made for it, declared with no upper bound as no local of a
  program is, which is an address and nothing else until the statement
  takes memory for it. The memory is a frame of the context's arena of
  frames, taken where the statement is and let go of after it. It is
  never the stack's, whatever the context chose: the stack gives
  nothing back before the method returns, and the statement may be in
  a loop. A statement that ends by a `STOP` leaves the frame to the
  call that ends, which lets go of every frame taken under it. Three
  statements no program writes say it to the rest of the translator:
  memory taken for a temporary array, given back, and the storage of
  one run of elements copied over another.
  - **One of text has elements as long as one of its values**, which is
    measured into a variable made for it before the memory is taken:
    `LEN` of the first value written out, of the first element of a
    section, or of what is stored to, none of which is worked out to be
    measured. The values of an array written out are of one length, as
    the language has it, and constants that are not are refused.
  - **Where the statement that reads it may jump, it is given back
    before the statement and not after.** For a test, a computed `GO
    TO` and what a `DO` counts by, the value that reads the memory is
    kept in a variable first, so that no path leaves with it taken.
  - **A function of the program's that gives text, given an array
    worked out**, has its value kept in a variable as long as the unit
    declares the function to give.
- **Text joined of pieces whose length is known only as the program
  runs is joined before its statement, in such memory.** FORTRAN 77
  allows a piece of the length a caller gives, a dummy argument declared
  `*(*)`, only where the text is assigned; Fortran 90 allows it wherever
  a value may stand, as in `WRITE (*, '(A)') 'file "' // TRIM(NAME) //
  '"'`. The method keeps no place for such a value, since a place is as
  long as the value can be at most.
  - **The length is measured first**, into a variable made for it:
    `LEN` of the text, which joins nothing and reads a trimmed piece
    for where its blanks begin.
  - **The place is a temporary array of text with one element**, as
    long as was measured. The pieces are joined into it, the statement
    reads it, and the memory is given back after the statement.

  - **Text assigned as a whole is left as it was**: joined where it is
    stored, with no place between.
  - **Trade-off taken**: a trimmed piece is looked at twice, once to
    measure and once to join. Joining into room for the untrimmed
    pieces would look once and take more memory than the value has.
  - **Not taken yet**, and refused by name: such text in a statement
    that names a label to go on at (`ERR=`, `END=`, `EOR=`, or a call
    with an alternate return); and in a list with what an implied `DO`
    there varies.
- **The copy that two sides which overlap want** is the first use of
  it: every value is worked out into a temporary array, and stored
  from there, so `S(2:5) = S(1:4)` gives what the language says and
  not what a loop from the first element would. A single value of text
  that reads the array stored to, `C(2:4) = C(1)`, is kept the same
  way, in one element.
- **A subscript that is an array of places is one more dimension that
  runs**, `A ( K )`, `A ( (/ 3, 1, 2 /) )`: over as many turns as the
  array of places has elements, with the subscript at a turn the value
  that array has there, worked out as any expression of arrays is.
  - The array of places is an array whole, a section, one written out,
    or an expression of arrays, and may itself be read through another.
    It is of whole numbers and of one dimension, or it is refused.
  - Read through, such a section stands wherever a section may; stored
    through, in an assignment and in a list that is read. Where the
    array stored to is read on the right through other places than it
    is stored through, the values are worked out into a temporary array
    first, as for any section that may lie over what is stored.
  - Given to a procedure it is a copy, and nothing is copied back: the
    language has no procedure store to it. `RANDOM_NUMBER` given one is
    refused for the same reason.
  - Its elements lie nowhere in order, so nothing takes it where it
    lies: `MATMUL` has it worked out into a temporary array before the
    kernel is given it.
  - Refused: an array stored to through places read from that array
    itself, `K ( K ) = ...`, where every place is to be read before
    anything is stored.
- **An array written out**, `(/ 1, N, 2*N /)`, is a temporary array
  given its values one after another. It may stand in an assignment
  over arrays and as an argument of a `CALL`.
- **One with an array or an implied `DO` among its values is worked out
  before the statement that has it**, `(/ B, ( I * I, I = 1, N ) /)`, as
  a function that gives an array is: by the loops FORTRAN 77 writes,
  into a temporary array the statement then names whole, wherever an
  array may stand.
  - Its values are gone through in the order they are written, an
    array's elements in the order they lie, and one array written out
    inside another is its values in its place.
  - How many elements it has is worked out before any is stored: an
    array has as many as its shape, and an implied `DO` as many as its
    turns times what a turn gives, none where its last value lies before
    its first. Where what a turn gives changes with the variable, `( (
    J, J = 1, I ), I = 1, N )`, the same loops are run once before, only
    to count.
  - The variable of an implied `DO` is one made for it, as the language
    has it: the unit's variable of that name keeps its value.
  - As a named constant or a first value, its values are worked out
    when translating, the variable's values being constants there:
    `INTEGER, PARAMETER :: K(6) = (/ ( I, I = 1, 6 ) /)`.
  - What is worked out once before a statement, a function over arrays
    or one that gives an array, is refused among the values of an
    implied `DO` where it is given the variable: it would be another
    value at each turn.
  - A statement that only stores such an array stores it twice, into
    the temporary array and from there: storing it where it goes at
    once is left until a program shows the cost.
- **What `TRANSFER` gives** is a temporary array with the storage of
  its source copied over it as it lies, no more than either has. Its
  mold says the type and nothing else. As an argument, the procedure
  has a copy, and what it stores there is gone when it returns: the
  reference compiler does the same, measured, where passing the source
  itself would have been less work. It is taken with its size given,
  of elements that lie together.
- **A section given to a procedure is passed where it lies, or as a
  copy brought back.** A procedure takes an array as the address of its
  first element and reads on from there, as FORTRAN 77 has it.
  - Where the elements lie one after another with none between, the
    section is written as its first element, and nothing is copied:
    the last dimension that runs goes by ones, and every dimension
    before it runs over the whole of its bounds, `A(3:7)`, `M(:,2:3)`.
    That is told from what is written; a section that lies together
    only for the values its subscripts have as the program runs is
    copied, which gives the same.
  - Any other, by a step, backwards, a row or a block, is copied into a
    temporary array before the call, which the procedure is given, and
    copied back after it, as the reference compiler does. The
    subscripts are kept in variables first, so that the copy goes back
    to the elements it was taken from whatever the procedure stored
    meanwhile. A section of a named constant is not copied back. A call
    with labels to return to copies back whichever way it returns.
  - It is so for a `CALL` and for a function, wherever one may stand.
    A function given a section that lies apart is called before the
    statement it stands in, as one given an array worked out is.
  - Of the procedures the language supplies, `RANDOM_SEED` takes a
    section of an array of one dimension that goes by ones, with how
    many elements it has, and `DATE_AND_TIME` any that lies together.
- **`TRANSFER` of one number read as another gives one value**, where
  it has no size and neither is an array: `BITS = TRANSFER ( X, BITS
  )`. It is the runtime's, wherever an expression may stand, given the
  value and both types: the bytes of the first as they lie, as many as
  the second type has. Its second argument says the type and is not
  worked out. Between numbers of one size, a real and the whole number
  of as many bytes, what it gives is the same on every machine; between
  sizes it is the bytes that come first in the machine's order, as a
  compiled program's are.
- **Not taken yet**, and refused by name: a section that lies apart
  given to a function in a subscript of another such section, or by its
  argument's name; an array written out in a list given
  what an implied `DO` there varies; a whole array whose last dimension has no upper bound, which no
  statement can mean; a function over arrays in a list given what an implied
  `DO` there varies, along a dimension known only as the program runs,
  along one dimension of an array of more than two, of text, or given
  `KIND=`; `SIZE` and its like asked of what a function that gives an
  array gives; `RESHAPE` given `PAD=` or `ORDER=`, or its shape any
  other way than those above; `TRANSFER` with no size of an array
  or to one, of text or of a logical value, or of a
  section whose elements do not lie together; and `LEN` of an array
  written out.

## A kind is written as the type it names, before the names of the unit are gathered

Fortran 90 says how wide a number is by a kind, a whole number known when
translating, where FORTRAN 77 has a type for each width. So `REAL(WP)` is
`DOUBLE PRECISION` where `WP` is eight, `0.5_WP` is `0.5D0`, `REAL ( X, WP
)` is `DBLE ( X )`, and `KIND ( 1.D0 )` is the number eight: written so on
the unit as it was parsed, and nothing after that knows of kinds. They are
of the language and not of the form, and are taken in fixed form as well.

- **A kind is the bytes of one number**, as the reference compiler has
  it: four and eight for a real, for each part of a complex value and
  for a whole number, four for a logical. A kind there is no type for,
  `REAL(16)` or `INTEGER(2)`, is refused.
- **A whole number of 64 bits is the one type FORTRAN 77 has no name
  for**, so it stays a type of its own after the kinds are written:
  `INTEGER(8)`, `INTEGER*8`, and a number written `5_8`. `INT` to that
  kind is written `INT8`, a name the compilers have for it.
  - With one of 32 bits it gives one of 64, and with a real the real.
    A number written with no kind is of 32 bits whatever it is stored
    to, so `2147483647 + 1` goes past 32 bits before it is stored, as
    the language has it.
  - Stored to one of 32 bits it is cut to that, which the translation
    writes as a conversion: C# makes none of itself, so one missed is
    refused when the translation is compiled, and never a wrong number.
  - It may be the variable of a `DO`, a subscript, a power, kept, in a
    `COMMON` block or given by `DATA`; the functions of whole numbers
    take it, `MOD`, `ABS`, `MAX`, `SIGN`, `DIM` and those over bits,
    whose place among the bits is a whole number of either size; and a
    product of matrices of it is the kernel's, which takes any number.
  - It is read and written by a format, by a list, in a field as wide
    as the reference compiler's, and unformatted in its eight bytes.
  - `SYSTEM_CLOCK` given variables of 64 bits counts nanoseconds; all
    of its variables are of one size.
- **A whole number of one size is not given where a procedure takes the
  other.** A number of another type passes where a procedure takes a
  number, since programs written to be compiled apart lean on that, but
  none leans on this: the procedure would read or store past what it
  was given, and which half of the wider it met would differ with the
  order of a machine's bytes, so that the call seems to work on one
  machine and fails on another. It is refused when translating, as the
  reference compiler refuses it where it sees both. A project's summary
  has the size of every argument, so the same holds for a procedure of
  another project.
- **Not taken yet of whole numbers of 64 bits**, and refused: one as
  the start or the end of a substring, as a unit number or a label's
  value, given to a procedure of the language that takes a default
  one, `RANDOM_SEED` among them; a logical of 64 bits; and the sizes
  of 8 and 16 bits.
- **What gives a kind**: a number; a named constant of the unit that
  was given one, by arithmetic too; `KIND` of a number as it is written
  or of a name declared before; `SELECTED_REAL_KIND`, which is four up
  to six digits and eight up to fifteen; and `SELECTED_INT_KIND`.
- **Where a kind may stand**: in parentheses after a type, with `KIND=`
  or without, in a declaration and before `FUNCTION`; after a number
  and an underscore; and as the last argument of `REAL`, `INT` and
  `CMPLX`, by its place or by `KIND=`, which is the one argument given
  by name that is taken.
- **A function of the language over constants is a constant**, as
  Fortran 90 has it, for those whose value here is the one a compiler
  works out: the conversions, rounding to a whole number, the square
  root, the absolute value, the largest and the smallest, and the
  character at a place in ASCII. With the
  functions that ask about a type, they are what the constants of a
  library say the limits of its numbers by, and those come out to the
  last bit as the reference compiler's do.

## A `SELECT CASE` is written as the block `IF` it stands for

Each `CASE` is a branch whose condition says that the value is one of the
case's, equal to a single value or within a run, and `CASE DEFAULT` is the
`ELSE`, wherever it stood: no value is of two cases, so the order of the
others changes nothing. It is of the language and not of the form, and is
taken in fixed form as well.

- **The parser hands it on as a block `IF` already**, with `SELECT
  CASE` and each `CASE` as the headers of the branches and an empty
  branch first, so nothing between the parser and the step that writes
  the conditions had to learn a new block. That step runs once the
  names of the unit are known, since how a value is compared depends on
  its type: a logical by `.EQV.`, the rest by `.EQ.`.
- **The value is worked out once**, into a variable made for it, unless
  it is a name or a number: a function that gives it is called once, as
  it is written once. Text has a length such a variable would have to
  be given, so it stays where it stands, and text that a function gives
  is refused.
- **Its label and its comments** are on the first statement of what it
  became, and each `CASE` keeps its own.
- **It is not the target language's own statement for choosing.** That
  statement takes only values known when compiling and no run with an
  end left out, and would be faster only where the cases are many;
  the plan has it among what the translator could write more
  simply.

## A named constant that is an array lies where the translation keeps its constants

`CHARACTER(LEN=9), PARAMETER :: MONTH(12) = (/ 'January  ', ... /)` is an
array the unit reads and never writes, whose elements are known when it is
translated. It is an array of the unit like any other, read by element,
written whole, passed to a procedure, and a method that names it takes the
address of its first element once, at its top. Only where the elements lie
differs: in the assembly, as a character constant's bytes do, so that
nothing is made when the unit is first called and nothing is kept for an
instance.

- **Its value** is an array written out, arrays written out inside it
  giving theirs in their place; a single value, which every element
  takes; or `RESHAPE` of an array written out to the array's own shape,
  which an array of more than one dimension needs, as the reference
  compiler has it. Each element is converted to the array's type and
  length as a constant's value is, and an array of `CHARACTER(LEN=*)`
  takes the length of its values, which is one for all of them.
- **Text is one constant of the library's block**, its elements end to
  end: `emitted-code.md`, [*A library keeps its character constants in
  one block*][]. The method reaches it by a name of the class for where
  it begins, and not by a number, `__text + _MONTH_of_TIMESTAMP`, and the
  block's file writes every element, with its subscripts, above that
  name, where an editor finds them from any use; a unit that names it
  is written the same when a constant added elsewhere moves it. With
  `"textConstantPooling": "disabled"` the method takes the address of a
  literal of the whole, as it does a constant's.
- **Numbers are a span of constants the class gives**,
  `private static ReadOnlySpan<double> _TAB_of_UNIT => [...]`, which the
  compiler keeps in the image: two numbers for each complex element, the
  integer a logical is stored as for each logical, a column to a line
  for an array of more than one dimension. The runtime's `AddrOf` takes
  its address. On a machine that keeps the most significant byte first
  the runtime gives a copy in that order, made once and never moved:
  [*Byte order*](../rules/portability.md#byte-order).
- **It is read-only where a character constant is**, and code that
  writes through the address of one, which FORTRAN forbids, meets what
  it meets there: `emitted-code.md`, [*A character constant's
  address is taken as it
  stands*](emitted-code.md#a-character-constants-address-is-taken-as-it-stands).
- **What would give it a value is refused**, as the reference compiler
  refuses it: an assignment to it or to an element, `DATA`, `EQUIVALENCE`
  with another variable, dimensions given after its `PARAMETER`; and so
  are an array written out for more than one dimension, a value of
  another number of elements, and values of different lengths.
- **Not taken yet**, and refused: an element of one in the value of
  another constant, one of a module, and one that a procedure inside the
  unit names.

## A module of constants is a class of them, nested in its library's, and a `USE` is the declaration of what it brings in

A module is a program unit that is never called: a place with a name that
holds what other units bring in by `USE`. Of what a module may hold, named
constants are taken, which is what a library says the limits of its numbers
by; `docs/planned/language-90.md`, [*Modules: what is still to build*][], has the design of the
rest.

- **The class.** A library has a static class `Modules`, and each module
  of it a static class there of the module's name, in a file of its
  own. A host reads a constant with no context:
  `Library.Modules.LIMITS.DHALF`. A number or a logical is a constant
  of the target language. What that language has no constant for is a
  property, read and never written: a complex number one that builds
  the value, which the just-in-time compiler writes in line down to the
  two numbers, and text one that gives its bytes where they lie in the
  assembly, with the blanks of its declared length. Neither has anything
  to set when the class is first used.
- **A `USE` is written as declarations, on the unit as it was parsed.**
  Each name it brings in becomes a named constant of the unit, under
  the name the `USE` gives it, with the value the module has for it,
  before kinds are written as types: a kind is often a constant of a
  module. With `ONLY` the names listed are brought in, and without it
  every name, those listed under their other names. Nothing after that
  knows of `USE`.
- **The constant of the unit is given by the module's own**, `const
  double half = Modules.LIMITS.DHALF;`, where the target language has a
  constant for its type. So the two stay one to whoever reads the code
  or asks an editor where a constant is used, and it costs nothing: the
  target language's compiler puts the value in.
- **A complex value and text are written where they are used**, as any
  constant of those types is, with the constant's name beside them as a
  note: `new FortranDoubleComplex(0.0, 1.0) /* LIMITS.ZUNIT */`, and
  `__text + 8 /* LIMITS.PREFIX = "D   " */` in the block of text. A
  constant of the unit's own is noted by its name alone. A method that
  names hundreds of them costs no more than one that names a few.
- **Where the settings ask, one of a module is reached by its name**:
  `"emit": { "namedConstantInlining": "disabled" }` writes
  `Modules.LIMITS.ZUNIT` and `AddrOf(Modules.LIMITS.PREFIX)`, so that an
  editor finds every use of the constant. The value is the same, and so
  is the code the just-in-time compiler writes where it writes the
  property in line; in a very long method it may run out of room to,
  and the property is then a call. A constant of the unit's own is
  written where it is used either way.
- **Modules are looked into before the units that use them**, wherever
  the two stand among the files, and a module after those it uses. So
  every file is parsed first, and only then are names gathered. Two
  modules that use each other are refused.
- **A module shows what it brought in from another as its own**, as the
  language has it where nothing is said to be private.
- **One name brought in from two modules is settled as the language
  settles it**, by what the name is and not by its value: one constant
  reached through two modules that show it is one, and a name that
  stands for several procedures in both stands for all their
  procedures. Two things under one name, two constants even of one
  value, are ambiguous: a unit may bring them in, and is refused where
  it names one, in what it does or in what it declares. The reference
  compiler says the same. A name a `USE` of the unit brings in that the
  unit declares again is refused, as the language refuses it; one that
  only the module the unit stands in, or the unit a procedure stood
  inside, has gives way to the unit's own declaration and its own
  `USE`. A module that brings in one name from two modules is refused
  by name for now, used or not.
- **A module of another project is used as one of the run is.** The
  summary of a project shows each of its modules: its constants, with
  each value as it is read back to the same bits, and the procedures
  and the names for several that it shows, each with how it is called
  and the length of the text it gives. A project translated against the
  summary writes what translating both at once writes, and reaches a
  procedure of the module through the property of the module's name on
  the other library.
- **Two projects may each have a module of one name**, which the
  language does not allow in one program:
  [`module-of-one-name-in-two-projects`](../../VARIANCES.md#module-of-one-name-in-two-projects).
  Which of them a unit takes its settings may say, `imports`:
  `translation.md`, [*A source says which project a module of one name
  in several is taken from*][], has the order and what is refused.
- **The language's own module of kinds**, `ISO_FORTRAN_ENV`, is known
  to the translator and written nowhere: its kinds are the bytes of one
  number, as everywhere here.
- **Not taken yet**, and refused by name: a variable or a type of a
  module, and what says that a name is private.

## A module that has procedures is a class one of which is made with its library, and its procedures are methods of that class

The class stands where the class of a module of constants does, nested in
`Modules` of its library's, with the constants in it as before; it is static
no longer.

- **The library makes it and holds it.** The library's constructor makes
  one of each such module last, with itself, and has it in a field
  `_NAME` and a public property `NAME`: a host calls
  `library.NAME.PROCEDURE(...)`. The module's constructor is internal and
  copies what a procedure takes from its library, the context, the
  memory of what is kept, the input and output and the region of the
  arena, under the names a procedure of the library has them by. So a
  procedure of a module is written as any procedure is.
- **A procedure of a module is known by the module's name, a dot and its
  own**, everywhere the translator keeps procedures: the catalogue of its
  source, the calls a method makes, where each lies in the arena. No name
  of the language has a dot, so a library and a module of it may each
  have a procedure of one name, and a unit may call both, one under
  another name. Only what is written drops the module's name, since the
  class says it.
- **A call says how its procedure is reached**: one of the same class by
  its name; one of a module from the library through the field,
  `_NAME.`; one of the library from a module through the library it was
  made with, `_library.`; one of another module through both. What does
  the work of a procedure, past the entry that looks for the arena, is
  reached the same way, so a chain of calls through modules opens the
  arena once.
- **The modules of a library share its region of the arena**, and its
  state: where the buffers of each procedure lie is worked out over the
  library and its modules as one, from who calls whom.
- **A `USE` brings a procedure in as it does a constant**: it is declared
  as a procedure of another unit, a function with its type, and with
  where it is from. `ONLY`, another name by `=>`, and a module that shows
  what it took from another all hold for it.
- **A procedure sees its module**: the constants of the module and the
  procedures beside it, without a `USE`, but for a name it declares
  itself. How each procedure of a module is called is found first, from
  its heading and its declarations, so that each sees the others whatever
  their order.
- **Each procedure is a file of its own**, `Modules.NAME.PROCEDURE.g.cs`,
  beside the module's.
- **A common block named in a procedure of a module** is the library's,
  which the class of the module stands in and reaches through the library
  it was made with: the blocks of the library and its modules are one
  set.
- **A procedure of a module passed as an argument** is given with the
  instance of its module, reached as a call would reach it, from the
  library, from the module itself or from another module; and a procedure
  of the library passed from within a module is given with the library.
  Its forwarder has the module's name after its own, since a name of the
  language has no dot.
- **A function of a module that gives text is declared where it is used
  with the length it gives**, as one inside another unit is, below: the
  module shows each such function with its length, worked out from its
  heading and its declarations, and a unit that uses the module, or a
  module that shows it on, declares it with that length. So does a
  procedure beside it in the module, and a name that stands for several
  such functions. One of the length its caller declares, `*(*)`, is
  refused as the language refuses it a function of a module; one whose
  length is worked out from its arguments as the program runs is refused
  by name for now.

## A name that stands for several procedures is written, at each reference, as the one the arguments suit

A module gives the name in an `INTERFACE` block that lists procedures of its
own by `MODULE PROCEDURE`. Which is meant is settled when translating, so
what is written is a call of one procedure, and nothing is chosen as the
program runs.

- **The block is one statement of the module**, gathered as it is read:
  the name, and the procedures listed. Each is to be a procedure the
  module has, and all functions or all subroutines.
- **A `USE` brings the name in with its procedures**, each under a name
  no program can write, and the name itself as a list of those. `ONLY`,
  another name by `=>`, and a module that shows what it took hold for it
  as for a procedure. A procedure of the module sees the name without a
  `USE`.
- **A procedure suits** where it takes as many arguments as are given
  and each is of the type and of the number of dimensions it declares:
  an array given whole has its dimensions, anything else none. The
  language sees to it that at most one suits; none, or more than one, is
  an error that names the reference.
- **It is done before anything else asks for types**, as a pass over the
  parsed unit like those for `SELECT CASE` and for statements over
  arrays, and from the arguments outwards, since a reference may stand
  among the arguments of another.
- **The name is in what is written too, for a host.** The module's class
  has a method of the name for each of its own procedures the name stands
  for, which passes on to that procedure; C# tells them apart by the
  types of the parameters. Translated code never calls them. Two
  procedures the language tells apart may be written with parameters of
  the same types, since an array and one value are both an address and a
  logical is kept as an integer: neither is then given the name, a
  comment says so, and each is called by its own. A name a module took
  from another has its methods in that module's class only.
- **Refused by name for now**: a block without a name, a block outside a
  module, anything in a block but `MODULE PROCEDURE`, an argument given
  under a name, and the name used without arguments.

## A procedure inside another is written as a procedure beside it, and given what it uses of it

A unit may hold procedures of its own after `CONTAINS`, which only it can
call. Each is taken out before the unit is looked into, and from there on
is a program unit like any other, in the class the unit is in. What it
used of the unit by standing in it, it is given in so many words: the
unit's declarations that cost nothing to repeat, and the unit's variables
as arguments.

- **Its name is the unit's, `_inner_`, and its own**, as
  `SISNAN_inner_SLAISNAN`: no program can write that, since a name is
  read in capitals, so it meets no procedure of the program, and two
  units may each hold a procedure of one name. The unit, and the
  procedures beside it, have their references to it written under that
  name and are told of it as of a procedure of another unit.
- **It keeps what it saw of the unit that costs nothing to keep**: what
  the unit brings in by `USE`, and how the unit types a name that is not
  declared, unless it says that itself. A function given no type keeps
  the one its first letter gave it, in so many words, whatever its new
  name begins with. In a module it sees the module as the unit does.
- **A name may so come in more than once**, by the procedure's own `USE`
  and by the unit's: the procedure's own stands, as a name it declares
  does.
- **The named constants of the unit it names are declared in it
  again**, with those they are given by, before its own declarations: a
  constant is the same wherever it is declared, and a kind the unit
  names once, `INTEGER, PARAMETER :: I8 = SELECTED_INT_KIND(18)`, is
  what its procedures declare their own variables by. A name the
  procedure declares itself stays its own.
- **A variable of the unit it names is one more argument, after its
  own.** FORTRAN passes an argument by its address, so the procedure
  reads and stores the unit's own variable, as the language has it, and
  nothing new is kept anywhere: the variable stays where the unit has
  it, a local, its place among the unit's buffers, its kept state or a
  `COMMON` block.
  - Each procedure is given those it names without declaring the name
    itself, in the order the unit declares them, and is declared them as
    the unit declares them, by type, bounds and length. Every call and
    reference of it, in the unit and in the procedures beside it, gives
    them.
  - One that calls another is given what that one is given, to hand on,
    whether it names it or not. Where it has a variable of its own under
    that name, which hides the unit's from it, it takes the unit's under
    a name no program writes, `STEP_of_HOST`.
  - A unit that calls itself has its variables once for each call, and a
    procedure inside it is given those of the call that called it.
  - It holds because a procedure inside a unit runs only while the unit
    does, so what it is given the address of is there for as long as it
    has it.
- **It costs what arguments cost, which was chosen over a block of the
  unit's variables.** The other way is to gather what the procedures use
  into one block and give its address alone. That is one argument
  however many variables there are, and makes every use of them, in the
  unit as well, a read through the block, where a procedure inside it is
  called or not. Arguments leave the unit's own use of its variables as
  it was, but for those whose address is now taken, and a procedure
  given many of them takes many arguments, which the compiler that runs
  the translation is then slower to write in line. `docs/planned` has the
  block as what to try where a program shows that cost.
- **Not taken yet**, and refused by the name used: a procedure given
  variables of the unit that is passed as an argument, since what calls
  it there would give it none; an allocatable array of the unit, which
  is more than its address; an array or text of the unit whose bounds or
  length name a variable of the unit; a statement function of the unit;
  and a name the unit types by its first letter and declares nowhere.
- **One that gives text is declared where it is called with the length
  it gives**, in the unit and in the procedures beside it, as a unit of
  FORTRAN 77 declares a function of text it calls. The length is to be
  known when translating: written, or worked out from constants. One of
  the length its caller declares, `*(*)`, is refused as the language
  refuses it a procedure inside another; one whose length is worked out
  from its arguments as the program runs is refused by name for now.
- **A main program that has no name holds them under the name it is
  written under**, `MAIN_inner_` and their own.
- **The kind in the heading of a function may be a constant the function
  brings in or declares**, as in `real(wp) function f ( x )` with the
  `USE` below it: the statements of a unit are read for kinds before its
  heading is.

## An allocatable array of a routine is an address, a record of it, and its bounds as variables

It is declared with a colon for each dimension, and has neither memory nor
bounds until `ALLOCATE` gives it both.

- **The record is a descriptor, `FortranArrayDescriptor<T>`**: the
  address of the first element, the size of an element, a version, the
  rank, what kind of array it is and a number for its type, and after it
  in memory a `FortranArrayDimension` for each dimension, its lower
  bound, how many elements lie along it and how many bytes from one to
  the next. That is the layout of the descriptor Fortran 2018 gives a C
  program. The elements are not in it.
- **`FortranArray1D<T>` to `FortranArray7D<T>` are that descriptor with
  room for its dimensions.** A routine declares the one of its array's
  rank as a local, which costs nothing to take, and everything else
  takes the address of the descriptor at its start.
- **The elements are a block of the context's heap**, counted under a
  use of their own. `ALLOCATE` takes it and `DEALLOCATE` gives it back,
  in any order, which an arena that gives back to a mark could not do.
  Nothing is said of what a new block holds.
- **Each bound is a variable made for it**, set from the record after
  every `ALLOCATE`. So the array is one whose bounds are known as the
  program runs, like an argument's, and an element is found, a column
  passed and a loop written as for any other. A lower bound has a
  variable only where some `ALLOCATE` of the array writes one, and is
  the number one otherwise.
- **A routine of FORTRAN 77 is passed the address**, of the array or of
  an element, and sees an array as it always did.
- **A failure is a status where the statement has `STAT=`**, the
  reference compiler's numbers: 5014 for an array that is allocated
  already, 5020 for memory that is not to be had, 1 for a `DEALLOCATE`
  of what is not allocated. Of several arrays in one statement none
  after the one that failed is touched. Without `STAT=` the program
  ends, by a `FortranAllocationException` with that number.
- **What is still allocated when the routine is left is given back**,
  however it is left: the statements of a routine that has such arrays
  stand in a block that does it. A zero-sized array is allocated, and
  begins at one.
- **An array assigned to one whole allocates it**, as Fortran 2003 has
  it and the reference compiler follows. Where the array is not
  allocated, or has another shape than what is assigned, it is given
  back and allocated again in that shape before the loops; where the
  shapes agree it keeps its bounds. An array assigned whole gives its
  own bounds, and anything else bounds that begin at one. `A = A + 1`
  has nothing to allocate, its right side being the array itself.
- **Refused by name for now, of that**: a right side that reads the
  array in another shape, which would be allocated again before it is
  read; and an array whose bounds do not begin at one assigned to one
  that no `ALLOCATE` gives lower bounds, which has no variable for them.
- **One that is kept between calls** has its record among what its unit
  keeps, made a record at the first call and read from there at every
  call after; its bounds are kept with it, and its memory stays
  allocated until the program does with it or the context is given
  back.
- **One of text** has elements as long as the text, which is known when
  translating.
- **`ERRMSG=` is given what went wrong**, where `STAT=` says something
  did, as the reference compiler words it: blanks after it, or cut short
  to the length of the text.
- **Refused, as the language refuses it**: an allocatable array named in
  a common block.
- **Not taken yet, and of features of their own**: an allocatable array
  of a module, which comes with the variables of a module; one that is
  an argument, and a colon for a dimension of an array that is not
  allocatable, which come with arguments of assumed shape; text of a
  length given by `ALLOCATE`, `SOURCE=` and `MOLD=`, which are of
  Fortran 2003; and more than seven dimensions, of Fortran 2008.

## What is asked of an array is answered from its bounds

`SIZE`, `LBOUND`, `UBOUND` and `SHAPE` ask how many elements an array has
and where its subscripts run, and `ALLOCATED` whether an allocatable array
has memory. None of them reads an element: each is worked out from the
bounds the unit has for the array, the same that say where an element
lies.

- **Of an array whole, the answer is written from its bounds.** Bounds
  known when translating give a number; an array sized by an argument,
  its bounds as the program has them; an allocatable array, the
  variables its bounds were read back into. A dimension whose upper
  bound is below its lower has no elements, and its bounds are then one
  and nought, as the language has them.
- **A dimension given as a variable** chooses among the dimensions as
  the program runs.
- **`SHAPE`, and a bound asked with no dimension, is an array**, written
  out as an array constructor of what each dimension is asked. It stands
  where a constructor does: in an assignment over arrays, as an
  argument of a call, and in a list that is written, where a
  constructor of single values is those values one after another.
- **Of a section, or of an expression of arrays**, the answer is worked
  out from the subscripts that run, before the statement is written as
  loops. Such an array begins at one along each dimension, as the
  language has it.
- **An allocatable array is allocated while it has an address**, which
  it has from an `ALLOCATE` that gave it memory to the `DEALLOCATE` that
  gives the memory back.
- **The last dimension of an array whose size is assumed has no upper
  bound**, so its size and that bound are refused, as the language
  refuses them.
- **Not taken yet**, and refused by name: a section or an expression of
  arrays asked of a dimension known only as the program runs; and
  `KIND=`, of a later standard.

[*Arrays: what is still to build*]: ../planned/language-90.md#arrays-what-is-still-to-build
[*Modules: what is still to build*]: ../planned/language-90.md#modules-what-is-still-to-build
[*`MATMUL` of arrays and sections is the kernel's*]: optimization.md#matmul-of-arrays-and-sections-is-the-kernels
[*A library keeps its character constants in one block*]: emitted-code.md#a-library-keeps-its-character-constants-in-one-block
[*A source says which project a module of one name in several is taken from*]: translation.md#a-source-says-which-project-a-module-of-one-name-in-several-is-taken-from
[*Where a method keeps its local buffers is the context's to say*]: memory.md#where-a-method-keeps-its-local-buffers-is-the-contexts-to-say
[*A call that needs buffers of its own takes a frame*]: memory.md#a-call-that-needs-buffers-of-its-own-takes-a-frame
[*One call takes a page of the stack for its buffers and no more*]: memory.md#one-call-takes-a-page-of-the-stack-for-its-buffers-and-no-more
