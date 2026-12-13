!> feature: Submodules
!> standard: Fortran 2008
!> area: Modules
!> status: not yet
!> order: 1560
module tools
  interface
    module subroutine show(k)
      integer :: k
    end subroutine show
  end interface
end module tools
submodule (tools) impl
contains
  module subroutine show(k)
    integer :: k
    print '(i3)', k
  end subroutine show
end submodule impl
program main
  use tools
  call show(3)
end program main
