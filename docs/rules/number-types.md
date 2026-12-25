# Number types

Applies when adding a method to the runtime that takes a number by its
value, adding a function of the language to the translator's table or to
the emitter, or adding a type of number.

## The rule

**Whatever takes a whole number of 32 bits and a real takes a whole number
of 64 bits too.** A method of the runtime with a form for `int` and a form
for `float` or `double` has a form for `long`, in the same change.

**Why.** C# gives a `long` to a parameter that is a `float` where the
method has none of its own, and says nothing. A translation that passed a
whole number of 64 bits to such a method would compile and work its value
out as a real: `_io.Write` wrote one as a real and `Fortran.Pow` raised
one as a real before they had their forms, and neither showed until a
program's output was set beside the reference compiler's.

**A test holds it.** `FortranIntegerOverloadTests`, in the runtime's
tests, goes through every public method of the runtime and fails for a
place among the parameters that one form takes as `int` and another as a
real, and none as `long`. It is not to be made to pass by leaving a form
out of its reach.

## What is safe as it is

- **An address is never given as another's.** A `long*` is not taken where
  an `int*` or a `float*` is asked for, so an argument passed by address,
  which is every argument of a procedure of the program, fails to compile
  and cannot go wrong quietly. Only a number passed by its value can.
- **A method with a form for `int` alone** refuses a `long`, since C#
  narrows nothing of itself.
- **The platform's own**, `Math.Abs`, `Math.Max`, `Math.Min`, have their
  forms for `long`.

## A function of the language

- **Its row in `Intrinsics` says which sizes it takes**: `I` is the
  default whole number alone, as a specific name of FORTRAN 77 takes, and
  `II` either size, as a generic name does.
- **The emitter gives the result the type of the argument** where the
  language does, `first.Type`, and never `DataType.Integer` written out.
  An argument that is a place or a count, as the second of `ISHFT`, is
  converted to the size the runtime's method takes.
- **It is tried with a whole number of 64 bits**, in
  `TranslatorInteger8Tests` or beside it, against the reference compiler.

## A type of number

A new one goes through every place a type is decided, and this is the
list the whole number of 64 bits went by: where it stands among the types
for which is the wider, `DataType`; what a kind or a size names it,
`KindLowering` and `SymbolTableBuilder`; how it is said in a message, and
what it may be a subscript or a `DO` variable of, `ExpressionTyper` and
`TypeChecker`; its constant, and the arithmetic of constants,
`Constant` and `ConstantEvaluator`; what the functions that ask about a
type answer, `NumericInquiry`; its storage, its size and how a number of
it is written, `CSharpSpellingExtensions`; a value of it passed as an
argument, `Fortran.Arg` and the emitter's slots; a first value and a
`DATA` value; reading and writing it by a format, by a list and
unformatted; a constant of a module, in the summary and back; and what a
procedure given another size is told, `CallChecker`.
