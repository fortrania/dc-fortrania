!> feature: `ERRMSG=` in `ALLOCATE` and `DEALLOCATE`
!> standard: Fortran 2003
!> area: Arrays
!> status: done
!> order: 1495
program main
  real, allocatable :: a(:)
  character(len=44) :: m
  integer :: s
  deallocate (a, stat=s, errmsg=m)
  print '(i2,1x,a)', s, m
end program main
