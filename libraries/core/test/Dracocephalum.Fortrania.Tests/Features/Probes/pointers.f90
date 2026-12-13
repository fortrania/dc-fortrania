program main
  integer, target :: a
  integer, pointer :: p
  a = 4
  p => a
  p = p + 1
  print '(i3,l2)', a, associated(p)
  nullify (p)
end program main
