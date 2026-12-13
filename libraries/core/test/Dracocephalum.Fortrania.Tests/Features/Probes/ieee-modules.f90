program main
  use ieee_arithmetic
  real :: x
  x = 1.0
  print '(l2)', ieee_is_nan(x)
end program main
