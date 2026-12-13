!> feature: Array constructors in square brackets
!> standard: Fortran 2003
!> area: Arrays
!> status: not yet
!> order: 1500
program main
  integer :: a(3)
  a = [1, 2, 3]
  print '(3i3)', a
end program main
