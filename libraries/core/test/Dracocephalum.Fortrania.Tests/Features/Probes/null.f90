!> feature: `NULL()`, a pointer that points at nothing from the start
!> standard: Fortran 95
!> area: Pointers
!> status: not yet
!> order: 1420
program main
  integer, pointer :: p => null()
  print '(l2)', associated(p)
end program main
