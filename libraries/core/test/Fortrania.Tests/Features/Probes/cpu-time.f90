!> feature: `CPU_TIME`
!> standard: Fortran 95
!> area: Intrinsic procedures
!> status: done
!> order: 1430
program main
  real :: t
  call cpu_time(t)
  print '(l2)', t >= 0.0
end program main
