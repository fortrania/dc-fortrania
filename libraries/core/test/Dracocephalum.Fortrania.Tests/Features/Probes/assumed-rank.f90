module tools
contains
  subroutine show(a)
    real :: a(..)
    print '(i3)', rank(a)
  end subroutine show
end module tools
program main
  use tools
  real :: x(2,2)
  call show(x)
end program main
