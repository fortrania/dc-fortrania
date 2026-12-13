program main
  real :: a(3), b(3)
  a = 2.0
  b = a * 3.0 + 1.0
  a = a + b
  print '(3f5.1)', a
end program main
