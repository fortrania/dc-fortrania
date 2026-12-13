program main
  real :: x
  x = 2.0
  associate (y => x * 3.0)
    print '(f5.1)', y
  end associate
end program main
