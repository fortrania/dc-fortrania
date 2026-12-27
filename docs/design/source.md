# Reading the source

How a file of source becomes statements: the lexer, Hollerith constants, how
lines end, free form and the conditions of the C preprocessor. One of the
parts of the design, which [`DESIGN.md`](../../DESIGN.md) lists.

## Fortrania's lexer finds no keywords

FORTRAN 77 gives blanks no meaning outside a character constant and reserves
no words. `DO 10 I = 1, 5` and `DO10I=1,5` are the same statement, and
`DO10I = 1.5` is an assignment to a variable. Whether a statement begins with
a keyword can only be decided by looking at the whole of it.

So the work is split. `Lexer` removes blanks and returns a run of letters and
digits as one name, without looking for keywords. The parser first decides
what kind of statement it has, and then splits a keyword off the front of a
name where that kind calls for one.

The alternative rejected was to treat blanks as separators, as later
standards do. It would lex the reference sources, which are written with
blanks in the conventional places, but it would not be FORTRAN 77, and the
translator is meant to be general.

## A Hollerith constant is a character constant that a number may take

`4HABCD` is a count, an `H`, and so many characters that are text whatever
they are. FORTRAN 77 keeps it in a format and names it elsewhere only as
what the standard before it had; the libraries of that time still pass
one to a routine and give one as a value in `DATA`.

### Nothing marks where one begins

`4HABCD` is spelled as the end of `REAL*4 HABCD` is. So one is taken only
where a constant may stand and a name may not go on: after an opening
parenthesis, a comma, a slash, an equals sign or an operator written between
periods, and after the asterisk of a repeat count in a `DATA` statement
alone. `HollerithConstant` has the rule, for the reader of lines, which must
not take a mark among the characters for the start of a comment or of a
constant, and for the lexer.

**The lexer writes it as a character constant** of its characters, and
gives it a token of its own kind. From there on it is a character
constant, with one thing more it may do: where a number is wanted, it is
its characters as they lie in memory.

- **Given to a number, in `DATA` or by an assignment**, it is that
  number: its characters from the left, blanks after them up to the size
  of what takes them, and no more characters than that size. The
  translation has the characters and not the number, `I = 4HABCD` as
  `i = Hollerith<int>("ABCD"u8)`, and the runtime reads the number from
  them. Which number four characters are depends on the order a machine
  keeps the bytes of a number in, and one translation runs on machines
  of either order: written as a number, it would print `DCBA` on the
  other. It was the one place where the translator would have written
  an order of bytes into what it translates. It costs nothing: the
  platform's compiler makes the one constant of it, which was looked at
  in the code it makes, and a reader sees the text. Where the characters
  written are not the ones the number takes, the constant as written
  stands beside them as a comment, `"TOOL"u8 /* 7HTOOLONG */`, and where
  some are dropped a warning says so. No compiler tried says anything of
  that.
- **Passed to a procedure that takes a number or an array of numbers**,
  it is the address of its characters and no length, with blanks after
  them up to a whole number of eight bytes, since the procedure reads
  numbers.
- **Passed to a procedure that takes text, or to one the translation
  does not have**, it is passed as a character constant is, with its
  count as its length.
- **Compared with a number it is refused**, as the reference compiler
  refuses it, and so is a character constant given to a number, which is
  not this.

All of it is what the reference compiler was seen to do, and Intel's
beside it. `VARIANCES.md` has the two places where the reference
compiler's answer is whatever lay in memory.

## How a file ends its lines is told from the file

A line feed ends a line, with a carriage return before it or without. A
carriage return on its own ended lines on systems of long ago, and is
also what a conversion or an editor leaves in the middle of a line by
accident. One file of a library counted has one, inside a comment.

**The file is counted before it is cut**, in `SourceLines`: the carriage
returns on their own, and the line feeds.

- **As many of the first as of the second, or more**: they are the
  file's line ends, and each ends a line as a line feed does.
- **Fewer**: they are strays. Each is taken out as though it were not
  there, ending nothing and filling no column, which is what the
  reference compiler does with one wherever it stands.

**What was taken out is said**, a warning with the count and the first
line. The second rule reads one file wrongly: a part from a system of
long ago set into a file that is not, whose lines then run together, and
in the fixed form what runs past column 72 is not read. The warning is
what tells whoever has such a file. A setting that says which rule a
file is read by is planned for the day one is met.

### A statement typed past column 72 is said too

Nothing past that column is read, which is the rule of the form: columns 73
to 80 were the number of a card in its deck. A statement that was typed too
long is cut the same way, silently, and then means something else or
nothing. So what a line of a statement has past column 72 is looked at, and
a warning says how many lines of the file have something there that is no
number of a card. The file is counted first, as it is for how its lines end:

- **Most lines of statements have something in columns 73 to 80**: the
  file is a deck of cards, and nothing there is warned of, whatever it
  is. Decks were numbered, or carried the name of the routine on every
  card, or the mark of a revision, and no rule tells all of those from
  the end of a statement by their look.
- **No more than half have**: every such line is counted. Nothing tells
  the number of one card from a statement typed too long, and what is
  not known is said.
- **Past column 80** nothing is the number of a card, in either.

A line that ends in a comment is not counted, since what is cut is the
comment's, and comment lines are not looked at. The number of a card
begins at column 73 with no blank before it, so a blank there tells
nothing: the validation suite has 72,323 such lines and the warning says
nothing of them.

**A name two files define is said with both files**, and each such name
of a run, where the first alone was said before and without the other
file. A library that comes as two sets of files, each with the helpers
of the other, is given as one set.

## Free form has a reader of its own, which gives what the reader of fixed form gives

A statement as a reader hands it on is its text, its label, its line and its
comments, and nothing of the columns it stood in: so the form of Fortran 90
is one more way to make statements, and the lexer, the parser and everything
after them are the same for both.

- **Which reader reads a file is told by the file's name**, free for one
  that ends in `.f90`, `.f95`, `.f03`, `.f08`, `.f18` or `.f23` and fixed
  for any other, unless the entry of the settings that names the file
  says `"form": "free"` or `"fixed"`. A file that is included is read in
  the form of the file that includes it.
- **A file of statements that is included is written where it is
  included.** A file of declarations alone stays its `INCLUDE`, the
  declarations of several units kept in one place. One that holds
  statements that do something has them written in its place before
  the unit's names are gathered, in the body of a unit, in the arm of a
  block `IF` or in a loop, and a file such a file includes the same
  way; nothing after that knows they came from another file. A file is
  read with its blocks closed within it, so what is written is whole
  statements and whole blocks. A fault in such a statement is told by
  its line in the file, and not yet with the file's name.
- **All of the form is read**: an ampersand at the end of a line that
  goes on, and at the start of the next where the statement is to go on
  from that character, which a name or a character constant cut in two
  needs; an exclamation mark before a comment; a semicolon between the
  statements of a line; a label before a statement.
- **A character constant cut in two goes on without the ampersand
  too.** The language asks for one at the start of the next line inside
  a constant. Programs leave it out, most often in a format written over
  several lines, and the reference compiler takes them: the constant
  goes on from the line's first character that is no blank.
- **Comments stay with their statement**, as in fixed form: those on
  lines of their own before it, those beside it, and those between its
  lines.
- **A line is read to its end, however long.** In this form the length
  of a line changes nothing of what it means, and the standard of 2023
  has lines of ten thousand characters; the reference compiler refuses
  one past 132 unless asked, which `VARIANCES.md` lists.
- **A blank does not yet count.** The lexer is that of fixed form, to
  which a blank outside a character constant is nothing. A program in
  free form reads the same with its blanks taken out, but for one that
  names a variable as a keyword and leans on the blank to tell the two.
- **A line for the C preprocessor that is no condition is refused**, as
  in fixed form.

## The conditions of the C preprocessor say which lines of a file are read

A library holds several builds in one file by them, with threads and
without, with one way of asking whether a number is one and with another.
`#if`, `#ifdef`, `#ifndef`, `#elif`, `#else` and `#endif` are taken, in both
forms of source, before a reader makes statements of the lines: a line the
conditions drop is not read at all, and a line of the preprocessor itself
never is. Lines keep their numbers.

- **The names are a translation's to define**, in `"definitions"` of a
  source of its settings, each with the whole number it is. None is
  defined unless said, which keeps what a file has for a build that
  defines nothing: of the largest library, the lines for one thread.
- **A condition is of whole numbers**, as the preprocessor has it: a
  name is the number it is defined as and nothing where it is not,
  `defined ( NAME )` is one or nothing, and the operators are those for
  comparing and for joining.
- **Only the conditions are taken.** A name is not replaced in the
  lines kept, and a line that defines, includes or asks anything else
  of the preprocessor is refused where it is kept, and not read where
  it is dropped.
- **Whatever the file is called.** The reference compiler runs the
  preprocessor for a file whose name says so, a capital letter in what
  follows the dot, or when asked. A line that begins with `#` is
  nothing in the language, so reading it as the preprocessor does
  changes no program.

What is left of free form is in `docs/planned/language-90.md`,
[*Free form: what is left*][].

[*Free form: what is left*]: ../planned/language-90.md#free-form-what-is-left
