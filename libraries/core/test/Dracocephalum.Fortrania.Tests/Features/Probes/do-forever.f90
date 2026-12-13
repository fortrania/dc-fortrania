program main
  integer :: i
  i = 0
  do
    i = i + 1
    if (i > 9) exit
  end do
  print '(i4)', i
end program main
