program main
  integer :: twice
  print '(i5)', twice(5)
end program main
function twice(n) result(f)
  integer :: n, f
  f = 2 * n
end function twice
