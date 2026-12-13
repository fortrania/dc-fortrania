!> feature: Arguments of assumed rank and assumed type, and the C descriptor
!> standard: Fortran 2018
!> area: Working with C
!> status: not yet
!> order: 1640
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
