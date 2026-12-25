!> feature: `MERGE`, one of two values by a condition
!> standard: Fortran 90
!> area: Arrays
!> status: in part
!> order: 965
!> note: Of numbers and of logical values; not of text.
program main
  integer :: a(4), b(4)
  a = (/ 1, 5, 2, 8 /)
  b = merge(a, 0, a > 1)
  print '(4i2,1x,i2)', b, merge(1, 2, a(1) > 3)
end program main
