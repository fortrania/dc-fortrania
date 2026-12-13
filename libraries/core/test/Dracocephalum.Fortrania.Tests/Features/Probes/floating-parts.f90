!> feature: `EXPONENT`, the power of two of a number
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: done
!> order: 1250
program main
  double precision :: d
  d = 8.0d0
  print '(i4)', exponent(d)
end program main
