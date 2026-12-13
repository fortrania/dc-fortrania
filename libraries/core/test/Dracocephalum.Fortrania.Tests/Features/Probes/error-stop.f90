!> feature: `ERROR STOP`, and `STOP` with any constant
!> standard: Fortran 2008
!> area: Control
!> status: not yet
!> order: 1600
program main
  integer :: i
  i = 1
  if (i == 2) error stop 3
  print '(a)', 'ok'
end program main
