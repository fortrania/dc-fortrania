module tools
contains
  elemental function twice(x) result(y)
    real, intent(in) :: x
    real :: y
    y = 2.0 * x
  end function twice
end module tools
program main
  use tools
  real :: a(3)
  a = twice((/ 1.0, 2.0, 3.0 /))
  print '(3f5.1)', a
end program main
