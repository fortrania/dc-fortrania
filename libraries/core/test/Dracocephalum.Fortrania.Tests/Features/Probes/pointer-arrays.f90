program main
  real, pointer :: p(:)
  allocate (p(3))
  p = 2.5
  print '(f5.1)', p(3)
  deallocate (p)
end program main
