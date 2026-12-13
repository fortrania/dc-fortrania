!> feature: `RANDOM_NUMBER` and `RANDOM_SEED`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: not yet
!> order: 1350
program main
  real :: x
  call random_number(x)
  print '(l2)', x >= 0.0 .and. x < 1.0
end program main
