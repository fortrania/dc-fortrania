!> feature: Assignment of whole arrays, and arithmetic on them element by element
!> standard: Fortran 90
!> area: Arrays
!> status: done
!> order: 780
program main
  real :: a(3), b(3)
  a = 2.0
  b = a * 3.0 + 1.0
  a = a + b
  print '(3f5.1)', a
end program main
