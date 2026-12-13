program main
  real, allocatable :: a(:,:)
  integer :: s
  allocate (a(2,3), stat=s)
  a(2,3) = 4.5
  print '(i2,f5.1)', s, a(2,3)
  deallocate (a)
end program main
