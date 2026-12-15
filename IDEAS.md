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

[*A kind is written as the type it names, before the names of the unit are gathered*]: docs/design/language-90.md#a-kind-is-written-as-the-type-it-names-before-the-names-of-the-unit-are-gathered
[*An extended-precision variant*]: docs/planned/product.md#an-extended-precision-variant
[*The routines of extended precision the largest library can call*]: docs/planned/product.md#the-routines-of-extended-precision-the-largest-library-can-call
