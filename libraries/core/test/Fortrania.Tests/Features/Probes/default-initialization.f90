!> feature: First values for the components of a type
!> standard: Fortran 95
!> area: Derived types
!> status: not yet
!> order: 1410
program main
  type counter
    integer :: n = 5
  end type counter
  type(counter) :: c
  print '(i3)', c%n
end program main
