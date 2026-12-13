!> feature: A first value given where a variable is declared
!> standard: Fortran 90
!> area: Declarations
!> status: not yet
!> order: 620
program main
  integer :: count = 4
  real :: x(2) = (/ 1.0, 2.0 /)
  print '(i3,2f5.1)', count, x
end program main
