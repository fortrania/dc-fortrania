!> feature: Array constructors, `(/ ... /)`
!> standard: Fortran 90
!> area: Arrays
!> status: done
!> order: 800
program main
  integer :: a(3)
  a = (/ 1, 4, 9 /)
  print '(3i4)', a
end program main
