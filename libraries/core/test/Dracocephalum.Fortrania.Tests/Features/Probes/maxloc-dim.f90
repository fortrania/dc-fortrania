!> feature: `MAXLOC` and `MINLOC` along a dimension of an array of several, and with `MASK=`
!> standard: Fortran 95
!> area: Arrays
!> status: not yet
!> order: 1380
program main
  integer :: a(2,2), k(2)
  a(1,1) = 1
  a(2,1) = 4
  a(1,2) = 3
  a(2,2) = 2
  k = maxloc(a, dim=1)
  print '(2i3)', k
end program main
