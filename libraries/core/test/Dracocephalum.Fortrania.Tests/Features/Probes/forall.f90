!> feature: `FORALL`, as a statement and as a block
!> standard: Fortran 95
!> area: Arrays
!> status: not yet
!> order: 1360
program main
  integer :: a(4), i
  forall (i = 1:4) a(i) = i * i
  print '(4i4)', a
end program main
