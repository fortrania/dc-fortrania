program main
  integer :: n
  n = 3
  call bump
  print '(i3)', n
contains
  subroutine bump
    n = n + 1
  end subroutine bump
end program main
