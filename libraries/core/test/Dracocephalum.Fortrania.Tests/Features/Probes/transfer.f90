!> feature: `TRANSFER`, storage read as another type
!> standard: Fortran 90
!> area: Arrays
!> status: in part
!> order: 980
!> note: With its size given, in an assignment over arrays and as an argument; not yet for one value.
program main
  integer :: k(2)
  double precision :: d(1)
  d(1) = 1.0d0
  k = transfer(d, k, 2)
  print '(2i12)', k
end program main
