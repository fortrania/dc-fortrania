!> feature: `POINTER` and `TARGET`, with `=>`, `ASSOCIATED` and `NULLIFY`
!> standard: Fortran 90
!> area: Pointers
!> status: not yet
!> order: 990
program main
  integer, target :: a
  integer, pointer :: p
  a = 4
  p => a
  p = p + 1
  print '(i3,l2)', a, associated(p)
  nullify (p)
end program main
