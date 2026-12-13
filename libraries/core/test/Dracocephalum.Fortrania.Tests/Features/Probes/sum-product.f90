!> feature: `SUM` and `PRODUCT`
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 930
program main
  real :: a(4)
  a = (/ 1.0, 2.0, 3.0, 4.0 /)
  print '(2f6.1)', sum(a), product(a)
end program main
