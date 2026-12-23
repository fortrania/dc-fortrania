# Unexplained: what was measured and not understood

What was seen, more than once, and has no explanation that was shown
to hold. One of the parts of what is planned, which
[`PLANNED.md`](../../PLANNED.md) lists. It is kept apart so that a
guess is not read as a finding, and so that none of it is lost in the
text of a change.

- **What belongs here**: something measured that the reasons known do
  not account for, and that nobody is about to look into. What is to
  be looked into next is in the plan of its part or in
  [`TODO.md`](../../TODO.md); what was never measured is in
  [`optimization.md`, *Measurements still to
  make*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/optimization.md#measurements-still-to-make).
- **What an entry says**: what was seen, with its figures; what was
  ruled out; the best guess, called a guess; and what would settle it.
- **When one is explained** the lesson goes to the design of its part,
  or to a comment in the code, and the entry is taken out.

Every figure is of one machine, an Intel processor of the Cascade Lake
generation, in one process with the contenders taken in turn.

## The kernel

### A small product spends 120 to 150 cycles before its loops

- **Seen**: a fused product of 8 to 32 a side takes some 120 to 150
  cycles more than its loops' operations come to, a cycle being a
  quarter of what one fused operation waits on the one before.
- **Ruled out**: what the entry checks. With the checks of the order
  taken out, nothing measurable changed.
- **Guess**: loops that turn a few times each, and are left each time
  as the processor did not foresee.
- **Would settle it**: the processor's counters of branches foreseen
  wrongly, read around one call.

### A vector of rows that makes no pair is slower than a pair

- **Seen**: in the loops of eight sums, a vector of rows taken alone
  by eight columns costs half as much again for each product as two
  vectors by four columns. Products of 12 and of 24 a side are where
  the kernel is furthest behind OpenBLAS.
- **Ruled out**: asking at each turn whether the rows are whole or
  under a mask; the two have loops of their own.
- **Guess**: eight values of the second matrix spread for eight
  operations, where a pair spreads four for eight.
- **Would settle it**: the same loop with the values spread ahead into
  memory, timed beside it.

### A branch in a loop's routine slowed loops it does not reach

- **Seen**: a branch to another routine, added inside the plain loops
  of a small product, cost a product of 16 by 16 by 16 a tenth of its
  time, though that product never takes the branch. Called from the
  routine that chooses, the same code cost nothing.
- **Ruled out**: the branch's own time, which is once a call.
- **Guess**: the platform's compiler keeps fewer of the loop's values
  in registers when the routine has a call in it.
- **Would settle it**: the machine code of the two, side by side.

### A product of 8 by 8 by 8 of rows that lie apart costs more than its copying

- **Seen**: with every other row of the first matrix taken, such a
  product takes 1.85 to 1.95 times what it takes of rows that lie
  together. The entry with steps of one takes 1.2, and copying the 64
  elements by the platform's own copy before the product 1.15 to 1.2.
  Some 0.6 of the product's time is not accounted for; at 16 a side
  it is 0.3, and at 32 a side 0.1.
- **Ruled out**: where the block brought together lies; the width of
  the vectors it is stored in, which was a part of it and is mended;
  the plan being copied from call to call.
- **Guess**: none that was tested.
- **Would settle it**: the pieces timed apart inside the kernel, the
  bringing together alone and the product alone after it.

### A large fused product of every other row takes a quarter longer

- **Seen**: at `Medium`, 1,024 by 1,020 by 1,024 with every other row
  of the first matrix takes 1.2 to 1.3 times the product of rows that
  lie together, where strict arithmetic takes 1.0. Copying the rows
  together first costs the same 1.2.
- **Ruled out**: packing one element at a time, which strict
  arithmetic does too.
- **Guess**: the fused routine packs blocks of half the height, and
  every other row of a matrix lies in twice the memory, so that a
  block's rows no longer fit the second cache.
- **Would settle it**: the same product with blocks of half the
  height again.
