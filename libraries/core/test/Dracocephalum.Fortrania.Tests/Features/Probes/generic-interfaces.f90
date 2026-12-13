!> feature: Generic names: one name for several procedures of a module, chosen by the arguments
!> standard: Fortran 90
!> area: Procedures
!> status: done
!> order: 1110
module tools
  interface show
    module procedure show_int, show_real
  end interface
contains
  subroutine show_int(k)
    integer :: k
    print '(a,i3)', 'int', k
  end subroutine show_int
  subroutine show_real(x)
    real :: x
    print '(a,f5.1)', 'real', x
  end subroutine show_real
end module tools
program main
  use tools
  call show(3)
  call show(2.5)
end program main
