!> feature: Bits tested, set, cleared, taken and moved: `BTEST`, `IBSET`, `IBCLR`, `IBITS`, `ISHFTC`, `MVBITS`, `BIT_SIZE`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: done
!> order: 1320
program main
  integer :: i
  i = 0
  call mvbits ( 11, 0, 4, i, 8 )
  print '(5i6,l2)', ibset(0, 3), ibclr(15, 0), ibits(12, 2, 2), ishftc(6, 1, 3), i + bit_size(i), btest(8, 3)
end program main
