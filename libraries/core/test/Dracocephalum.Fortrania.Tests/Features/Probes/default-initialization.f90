program main
  type counter
    integer :: n = 5
  end type counter
  type(counter) :: c
  print '(i3)', c%n
end program main
