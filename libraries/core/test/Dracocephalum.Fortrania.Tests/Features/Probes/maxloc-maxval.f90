!> feature: `MAXVAL`, `MINVAL`, `MAXLOC` and `MINLOC` of an array of one dimension
!> standard: Fortran 90
!> area: Arrays
!> status: done
!> order: 920
program main
  real :: a(4)
  a = (/ 3.0, 9.0, -1.0, 4.0 /)
  print '(2f5.1,2i3)', maxval(a), minval(a), maxloc(a, 1), minloc(a, 1)
end program main
