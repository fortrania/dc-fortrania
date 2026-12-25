!> feature: `PACK`, `UNPACK`, `SPREAD`, `CSHIFT` and `EOSHIFT`
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 970
program main
  integer :: a(4)
  a = (/ 1, 5, 2, 8 /)
  print '(4i2)', cshift(a, 1)
end program main
