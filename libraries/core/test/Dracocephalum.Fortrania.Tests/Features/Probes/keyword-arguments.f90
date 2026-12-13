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
