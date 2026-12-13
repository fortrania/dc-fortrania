module sizes
  integer, parameter :: n = 4
  double precision, parameter :: half = 0.5d0
end module sizes
program main
  use sizes
  print '(i3,f5.2)', n, half
end program main
