program main
  integer :: a(6), b(2,3), i
  do i = 1, 6
    a(i) = i
  end do
  a(2:6:2) = 0
  b(:, 2) = a(1:2)
  b(1, :) = 9
  print '(6i2,1x,3i2)', a, b(1, 1), b(1, 2), b(1, 3)
end program main
