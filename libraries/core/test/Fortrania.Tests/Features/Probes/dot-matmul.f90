!> feature: `DOT_PRODUCT`, `MATMUL` and `TRANSPOSE`
!> standard: Fortran 90
!> area: Arrays
!> status: in part
!> order: 940
!> note: `DOT_PRODUCT`; not yet `MATMUL` or `TRANSPOSE`, which give an array.
program main
  real :: v(3), w(3)
  v = (/ 1.0, 2.0, 3.0 /)
  w = (/ 4.0, -5.0, 6.0 /)
  print '(f6.1)', dot_product(v, w)
end program main
