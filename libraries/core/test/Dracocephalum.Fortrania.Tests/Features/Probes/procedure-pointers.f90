program main
  procedure(real), pointer :: f
  intrinsic :: sin
  f => sin
  print '(f5.1)', f(0.0)
end program main
