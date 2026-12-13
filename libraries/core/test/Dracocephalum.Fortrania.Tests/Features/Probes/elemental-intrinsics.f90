!> feature: Intrinsic functions applied to an array, element by element
!> standard: Fortran 90
!> area: Arrays
!> status: done
!> order: 820
program main
  real :: a(3)
  a = (/ 1.0, 4.0, 9.0 /)
  a = sqrt(a) + abs(-a)
  print '(3f6.1)', a
end program main
