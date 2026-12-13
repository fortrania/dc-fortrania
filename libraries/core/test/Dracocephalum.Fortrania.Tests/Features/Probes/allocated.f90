!> feature: `ALLOCATED`, asking whether an array is allocated
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 870
program main
  real, allocatable :: a(:)
  print '(l2)', allocated(a)
  allocate (a(3))
  print '(l2)', allocated(a)
end program main
