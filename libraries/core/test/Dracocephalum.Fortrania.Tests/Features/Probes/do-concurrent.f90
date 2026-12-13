program main
  integer :: a(4), i
  do concurrent (i = 1:4)
    a(i) = i * 2
  end do
  print '(4i3)', a
end program main
