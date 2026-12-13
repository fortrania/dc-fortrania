!> feature: Internal procedures that use the variables of the unit they stand in
!> standard: Fortran 90
!> area: Procedures
!> status: not yet
!> order: 1030
program main
  integer :: n
  n = 3
  call bump
  print '(i3)', n
contains
  subroutine bump
    n = n + 1
  end subroutine bump
end program main
