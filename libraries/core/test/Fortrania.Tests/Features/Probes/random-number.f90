!> feature: `RANDOM_NUMBER` and `RANDOM_SEED`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: done
!> order: 1350
!> variances: random-seed-byte-order
program main
  real :: x
  call random_number(x)
  print '(l2)', x >= 0.0 .and. x < 1.0
end program main
