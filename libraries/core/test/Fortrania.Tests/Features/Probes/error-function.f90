!> feature: `ERF` and `ERFC`, the error function and its complement
!> standard: Fortran 2008
!> area: Intrinsic procedures
!> status: done
!> order: 1615
program main
  double precision :: x
  x = 0.5d0
  print '(2f12.8)', erf ( x ), erfc ( x )
end program main
