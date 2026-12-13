program main
  type point
    real :: x, y
  end type point
  type(point) :: p
  p%x = 1.5
  p%y = 2.5
  print '(2f5.1)', p%x, p%y
end program main
