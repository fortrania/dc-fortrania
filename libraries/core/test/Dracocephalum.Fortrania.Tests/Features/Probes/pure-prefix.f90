program main
  integer :: twice
  print '(i3)', twice(4)
end program main
pure function twice(k) result(n)
  integer, intent(in) :: k
  integer :: n
  n = 2 * k
end function twice
