program main
  call work
  call work
  print '(a)', 'ok'
end program main
subroutine work
  real, allocatable :: a(:)
  allocate (a(3))
  a(1) = 1.0
end subroutine work
