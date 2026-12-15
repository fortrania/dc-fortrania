!> feature: `DOT_PRODUCT`, `MATMUL` and `TRANSPOSE`
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 940
program main
  real :: a(2,2), b(2,2), v(2), d
  a(1,1) = 1.0
  a(2,1) = 2.0
  a(1,2) = 3.0
  a(2,2) = 4.0
  v = 1.0
  d = dot_product(v, v)
  b = matmul(a, a)
  print '(5f6.1)', d, b
end program main
