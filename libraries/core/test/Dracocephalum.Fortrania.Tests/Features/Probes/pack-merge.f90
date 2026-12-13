!> feature: `PACK`, `UNPACK`, `MERGE`, `SPREAD`, `CSHIFT` and `EOSHIFT`
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 970
program main
  integer :: a(4), b(4)
  a = (/ 1, 5, 2, 8 /)
  b = merge(a, 0, a > 1)
  print '(4i2,1x,4i2)', b, cshift(a, 1)
end program main
