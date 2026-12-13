program main
  type point
    real :: x, y
  end type point
  type(point) :: p, q
  p = point(1.5, 2.5)
  q = p
  print '(2f5.1)', q%x, q%y
end program main
