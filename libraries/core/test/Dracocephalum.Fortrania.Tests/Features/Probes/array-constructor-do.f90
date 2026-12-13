program main
  integer :: a(5), i
  a = (/ 1, (i * i, i = 2, 4), 99 /)
  print '(5i4)', a
end program main
