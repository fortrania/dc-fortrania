program main
  integer, parameter :: n = 3
  real, dimension(n) :: x
  integer, save :: kept
  x = 1.5
  kept = n
  print '(3f5.1,i3)', x, kept
end program main
