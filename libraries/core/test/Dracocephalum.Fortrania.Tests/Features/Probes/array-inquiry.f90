!> feature: `SIZE`, `SHAPE`, `LBOUND` and `UBOUND`
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 910
program main
  real :: a(0:2, 4)
  print '(6i3)', size(a), size(a, 2), lbound(a, 1), ubound(a, 1), shape(a)
end program main
