!> feature: `GET_COMMAND_ARGUMENT`, `COMMAND_ARGUMENT_COUNT` and `GET_ENVIRONMENT_VARIABLE`
!> standard: Fortran 2003
!> area: Intrinsic procedures
!> status: not yet
!> order: 1540
program main
  print '(l2)', command_argument_count() >= 0
end program main
