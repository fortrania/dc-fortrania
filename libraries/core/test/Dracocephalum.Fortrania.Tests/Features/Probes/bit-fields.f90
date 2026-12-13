!> feature: Bits tested, set, cleared, taken and moved: `BTEST`, `IBSET`, `IBCLR`, `IBITS`, `ISHFTC`, `MVBITS`, `BIT_SIZE`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: not yet
!> order: 1320
program main
  print '(3i5,l2)', ibset(0, 3), ibclr(15, 0), ibits(12, 2, 2), btest(8, 3)
end program main
