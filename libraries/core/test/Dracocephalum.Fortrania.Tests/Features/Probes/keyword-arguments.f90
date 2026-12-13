!> feature: Arguments given by name
!> standard: Fortran 90
!> area: Procedures
!> status: not yet
!> order: 1090
module tools
contains
  subroutine show(first, second)
    integer, intent(in) :: first, second
    print '(2i3)', first, second
  end subroutine show
end module tools
program main
  use tools
  call show(second=2, first=1)
end program main
