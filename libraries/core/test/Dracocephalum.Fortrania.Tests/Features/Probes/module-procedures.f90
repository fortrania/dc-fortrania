module helpers
contains
  integer function twice(k)
    integer :: k
    twice = 2 * k
  end function twice
end module helpers
program main
  use helpers
  print '(i3)', twice(4)
end program main
