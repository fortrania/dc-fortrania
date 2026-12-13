!> feature: `BIND(C)` and the module `ISO_C_BINDING`
!> standard: Fortran 2003
!> area: Working with C
!> status: not yet
!> order: 1460
program main
  use iso_c_binding
  integer(c_int) :: i
  i = 3
  print '(i3)', i
end program main
