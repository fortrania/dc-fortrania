!> feature: `PRECISION` and `RANGE`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: not yet
!> order: 1240
program main
  double precision :: d
  print '(2i5)', precision(d), range(d)
end program main
