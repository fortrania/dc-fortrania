# What is known of a program

What a name means in a program unit, and what one unit, and one project,
knows of another. One of the parts of the design, which
[`DESIGN.md`](../../DESIGN.md) lists.

## What a name means is kept per program unit, not per use

In FORTRAN 77 a name stands for one thing throughout a program unit: a
variable, a named constant, a function, a subroutine. `F(X)` is an array
element everywhere in the unit or a function reference everywhere in it,
and the text of one statement cannot say which. Declarations and every use
in the unit decide it together.

So the parser leaves `F(X)` undecided, as one kind of node, and analysis
answers once per name: the `SymbolTable` of a unit gives each name its kind
and type. A later stage that meets `F(X)` looks `F` up. No second tree with
the answer written into each node is built, because the answer never
differs from node to node.

The two exceptions are narrow and are handled where they arise. Inside a
function its own name is the variable that holds the result. And a statement
function's dummy arguments are names of that one statement, sharing only
their type with the unit's variable of the same name.

## What crosses program units is a summary, not a tree

To translate a call, Fortrania has to know the procedure called: how many
arguments it takes, which are arrays, what type each is. That is a fact about
another program unit, often in another file.

Each unit is therefore reduced to a `UnitSummary`: how each of its entry
points is called, and every call it makes itself. A summary holds nothing of
the unit's text. A program is read in two passes: the first keeps only the
summaries, in a `ProcedureCatalogue`, and the second reads each file again
and translates it with the catalogue at hand. No more than one file's tree
is in memory at a time, and a file needs translating again only when it, an
include file it names, or the summary of something it calls has changed.

The role is that of a C header, except that nobody writes it: FORTRAN 77 has
no declarations of other units' procedures, so the summary is drawn from the
definition.

Calls are set against definitions with a light hand. The language asks that
arguments agree in type and shape, but a compiler that takes one file at a
time cannot check it, and programs written for such compilers lean on
arguments being passed by address: one value where an array is expected, an
array of one type read as another, a function called as a subroutine for its
side effects. `CallChecker` passes all of these and refuses only what no
address can stand in for, such as a wrong number of arguments or text where
a number is expected.

Whether a procedure reads or writes an argument is often decided several
calls down, where the argument finally meets an assignment. A summary
therefore records two things per dummy argument: what the unit's own
statements do with it, and each place it is passed on. `ArgumentEffects`
follows those places through the summaries of the whole program until the
answers stop growing. It never needs a tree, and it can be given the answers
of a library worked out earlier.

The answer is kept per entry point, not per program unit. A unit with
several `ENTRY` statements is commonly one routine that stores a value and
another that returns it, sharing a dummy argument's name; taken as a whole
that argument would be both read and written, and so would every argument
passed to either routine anywhere in the program. Each entry point answers
only for the statements control reaches from it.

Where nothing can be known the answer is both: an argument passed to a
procedure that is itself a dummy argument, or to one the program does not
define. And nothing is said about order, so an argument that is written and
then read back counts as read.
