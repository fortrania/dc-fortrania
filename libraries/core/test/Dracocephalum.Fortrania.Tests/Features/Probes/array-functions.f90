!> feature: Functions that give an array
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 900
module tools
contains
  function doubled(a)
    real, intent(in) :: a(3)
    real :: doubled(3)
    doubled = 2.0 * a
  end function doubled
end module tools
program main
  use tools
  real :: a(3)
  a = 1.5
  a = doubled(a)
  print '(3f5.1)', a
end program main
