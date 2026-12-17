!> feature: `DOT_PRODUCT`, `MATMUL` and `TRANSPOSE`
!> standard: Fortran 90
!> area: Arrays
!> status: done
!> order: 940
program main
  real :: v(3), w(3), a(2,3), b(3,2), c(2,2)
  v = (/ 1.0, 2.0, 3.0 /)
  w = (/ 4.0, -5.0, 6.0 /)
  print '(f6.1)', dot_product(v, w)
  a = reshape((/ 1.0, 2.0, 3.0, 4.0, 5.0, 6.0 /), (/ 2, 3 /))
  b = transpose(a)
  c = matmul(a, b)
  print '(4f6.1)', c
end program main
