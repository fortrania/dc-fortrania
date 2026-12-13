module limits
  integer, parameter :: n = 4, m = 5
end module limits
program main
  use limits, only: k => n
  print '(i3)', k
end program main
