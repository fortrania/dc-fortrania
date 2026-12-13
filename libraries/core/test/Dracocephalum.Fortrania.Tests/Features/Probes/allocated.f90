program main
  real, allocatable :: a(:)
  print '(l2)', allocated(a)
  allocate (a(3))
  print '(l2)', allocated(a)
end program main
