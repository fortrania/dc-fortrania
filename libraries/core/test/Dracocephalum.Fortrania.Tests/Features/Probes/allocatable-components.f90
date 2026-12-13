!> feature: Allocatable components, arguments and function results, and an assignment that allocates
!> standard: Fortran 2003
!> area: Arrays
!> status: not yet
!> order: 1490
program main
  real, allocatable :: a(:)
  a = (/ 1.0, 2.0, 3.0 /)
  print '(i3)', size(a)
end program main
