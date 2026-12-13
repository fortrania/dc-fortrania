!> feature: The other parts of a number: `FRACTION`, `NEAREST`, `SPACING`, `SCALE`, `SET_EXPONENT`, `RRSPACING`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: not yet
!> order: 1260
program main
  double precision :: d
  d = 8.0d0
  print '(f6.3,es12.4)', fraction(d), spacing(d)
end program main
