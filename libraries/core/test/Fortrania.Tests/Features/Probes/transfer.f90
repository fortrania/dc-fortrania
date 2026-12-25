!> feature: `TRANSFER`, storage read as another type
!> standard: Fortran 90
!> area: Arrays
!> status: in part
!> order: 980
!> note: With its size given, in an assignment over arrays and as an argument, and of one number read as another; not yet with no size of an array, nor of text.
program main
  integer :: k(2)
  double precision :: d(1)
  d(1) = 1.0d0
  k = transfer(d, k, 2)
  print '(2i12,1x,i12)', k, transfer(1.0, 1)
end program main
