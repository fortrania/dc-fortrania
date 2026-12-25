!> feature: Internal procedures that use the variables of the unit they stand in
!> standard: Fortran 90
!> area: Procedures
!> status: in part
!> order: 1030
!> note: Not one that is passed as an argument, nor an allocatable array or an array whose bounds name a variable of the unit.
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
