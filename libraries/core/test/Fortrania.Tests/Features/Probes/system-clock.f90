!> feature: `SYSTEM_CLOCK`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: done
!> order: 1340
!> variances: system-clock-step
program main
  integer :: c, r
  call system_clock(c, r)
  print '(l2)', r > 0
end program main
