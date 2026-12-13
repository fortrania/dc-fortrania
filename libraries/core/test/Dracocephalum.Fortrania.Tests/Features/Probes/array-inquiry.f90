program main
  real :: a(0:2, 4)
  print '(6i3)', size(a), size(a, 2), lbound(a, 1), ubound(a, 1), shape(a)
end program main
