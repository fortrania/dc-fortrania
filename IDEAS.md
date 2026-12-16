# Ideas

What someone thought of and nobody has decided belongs to the product. An
entry promises nothing: it may turn out not to be worth doing, and says
what would settle it where that is known. One that is taken up moves to
[`PLANNED.md`](PLANNED.md) or [`TODO.md`](TODO.md), and leaves this file
in the change that takes it up.

## Reals of more than double precision as types of their own

**`REAL(10)` and `REAL(16)`, and the complex values made of them, are
refused today**, as any kind with no type is: [*A kind is written as
the type it names, before the names of the unit are gathered*][]. .NET
has no floating-point type wider than `double`, so the translator has
nothing to write them as. Sooner or later a source will need them.

- **`REAL(16)` is IEEE quadruple precision** under the reference
  compiler, computed in software. A type of our own would have to give
  the same bits to give the same results: a pair of `double` values
  carries about as many digits but rounds otherwise.
- **`REAL(10)` is the 80-bit format of the x87 unit**, which only
  machines of that family have; the reference compiler has no such kind
  on others. Taken as `REAL(16)`, or refused for good, are both open.
- **It would share its type with what is planned for wider
  precision**: [*An extended-precision variant*][] and [*The routines of
  extended precision the largest library can call*][].
- **What would settle it**: a library worth translating that declares
  them, and a measure of what a software type costs beside the reference
  compiler's.

## How what a compiler is told maps onto Fortrania's settings

**A guide for whoever comes from a compiler of the language**: what is
done with gfortran, Intel's ifx or LLVM's flang, and what does the same
here. Where `USE` finds a module (`-I` and the files of modules; the run's
projects, their summaries and `imports`); names for the preprocessor (`-D`
and `-U`; `definitions`); folders to include from (`-I`; `includes`); the
standard (`-std=`; the settings planned for it); whole numbers of 64 bits
by default (`-fdefault-integer-8`, `-i8`; a setting proposed); libraries
built apart (static or loaded as the program runs, and the order they are
linked in; projects and references); and a global name two of them have
(an error of the linker, or a call that silently reaches the first loaded;
refused, or chosen by `imports`).

- **It is of the tools, and not of the language.** What translated code
  does otherwise than the reference compiler, where the language leaves it
  to a compiler, is [`VARIANCES.md`](VARIANCES.md)'s, which sets a second
  compiler against it already; this would say how a build is made.
- **What would settle it**: the review of the documents, booked after the
  largest library runs, which is to sort what each document holds; and the
  settings for the standard, without which the table has holes.
- **Taken up, it takes with it the rows of `VARIANCES.md` that are of the
  tools**, such as two modules of one name in two projects, in one change:
  until then they stand there, as every difference from the reference
  compiler does.

[*A kind is written as the type it names, before the names of the unit are gathered*]: docs/design/language-90.md#a-kind-is-written-as-the-type-it-names-before-the-names-of-the-unit-are-gathered
[*An extended-precision variant*]: docs/planned/product.md#an-extended-precision-variant
[*The routines of extended precision the largest library can call*]: docs/planned/product.md#the-routines-of-extended-precision-the-largest-library-can-call
