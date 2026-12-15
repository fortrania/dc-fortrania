!> feature: Allocatable components, arguments and function results, and an assignment that allocates
!> standard: Fortran 2003
!> area: Arrays
!> status: in part
!> order: 1490
!> note: An assignment that allocates; not yet components, arguments or function results.
program main
  real, allocatable :: a(:)
  a = (/ 1.0, 2.0, 3.0 /)
  print '(i3)', size(a)
end program main
