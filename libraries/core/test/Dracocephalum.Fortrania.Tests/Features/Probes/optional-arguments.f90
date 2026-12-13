!> feature: `OPTIONAL` arguments and `PRESENT`
!> standard: Fortran 90
!> area: Procedures
!> status: not yet
!> order: 1080
module tools
contains
  subroutine show(a, b)
    integer, intent(in) :: a
    integer, intent(in), optional :: b
    if (present(b)) then
      print '(2i3)', a, b
    else
      print '(i3)', a
    end if
  end subroutine show
end module tools
program main
  use tools
  call show(1)
  call show(1, 2)
end program main
