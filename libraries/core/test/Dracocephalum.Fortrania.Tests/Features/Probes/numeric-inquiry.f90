!> feature: What a type can hold: `HUGE`, `TINY`, `EPSILON`, `RADIX`, `DIGITS`, `MAXEXPONENT`, `MINEXPONENT`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: done
!> order: 1230
program main
  double precision :: d
  print '(i12,2i4,es12.4)', huge(1), digits(d), radix(d), epsilon(1.0)
  print '(2i5)', maxexponent(d), minexponent(d)
end program main
