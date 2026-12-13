program main
  print '(i3)', twice(4)
contains
  integer function twice(k)
    integer :: k
    twice = 2 * k
  end function twice
end program main
