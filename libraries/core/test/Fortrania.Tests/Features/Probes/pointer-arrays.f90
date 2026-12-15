!> feature: Pointers to arrays and to sections, and memory allocated for a pointer
!> standard: Fortran 90
!> area: Pointers
!> status: not yet
!> order: 1000
program main
  real, pointer :: p(:)
  allocate (p(3))
  p = 2.5
  print '(f5.1)', p(3)
  deallocate (p)
end program main
