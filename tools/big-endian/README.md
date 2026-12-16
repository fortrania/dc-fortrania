# big-endian

What can be run on a machine that keeps the most significant byte of a
number first. No runner is one, so the workflow
[`big-endian.yml`](../../.github/workflows/big-endian.yml) emulates one: an
s390x Linux under QEMU, in a container on an x64 runner. It is slow, and is
started by hand.

**The probes** are small programs for gfortran alone, with nothing of
Fortrania in them. Each prints a line whose bytes depend on the machine's
order, and the workflow sets the lines from the two machines side by side
in its summary. They are what the runtime is to match on each machine:

- `order`: the bytes of the integer 1, which say which machine a line is from;
- `hollerith` and `equivalence`: the number four characters are, given to an
  integer as a Hollerith constant or sharing its storage;
- `transfer`: which of two integers holds the sign of a double precision 1;
- `random`: the first reals after a seed is put, as bits;
- `unformatted`: the bytes of an unformatted record, in the machine's order
  and in each order `CONVERT=` names.

`run.sh` builds and runs them all, and runs on any machine with gfortran:

```sh
sh tools/big-endian/run.sh
```

**The tests** of the runtime, the translator and the command are built on
the runner and run on the emulated machine, each in a job of its own: the
translator's and the command's translate programs, compile them and run
them there, end to end. .NET there is Mono's runtime and not the one it
runs on elsewhere.
A test whose expected value was taken on a machine of the other order fails
there, as a runtime that has the order wrong does, and each failure is to
be told apart.

**The image pages** are where a character constant lies, which translated
code reaches by its address in the assembly's image. The project in
`image-pages` finds the page in the system's map of the process and says
whether a store there would be let through, on the runner and on the
emulated machine, where .NET loads assemblies its own way. Under QEMU the
map is the emulator's account of the process, which is a guide and no
proof.
