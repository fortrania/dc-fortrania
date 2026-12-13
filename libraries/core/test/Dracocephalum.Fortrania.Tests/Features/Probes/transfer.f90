program main
  integer :: k(2)
  double precision :: d(1)
  d(1) = 1.0d0
  k = transfer(d, k, 2)
  print '(2i12)', k
end program main
