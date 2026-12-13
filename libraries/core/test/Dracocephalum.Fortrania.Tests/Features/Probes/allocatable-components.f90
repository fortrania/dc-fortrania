program main
  real, allocatable :: a(:)
  a = (/ 1.0, 2.0, 3.0 /)
  print '(i3)', size(a)
end program main
