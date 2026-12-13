!> feature: Structures as arguments and as function results
!> standard: Fortran 90
!> area: Derived types
!> status: not yet
!> order: 690
module shapes
  type point
    real :: x, y
  end type point
contains
  function mirror(p) result(q)
    type(point), intent(in) :: p
    type(point) :: q
    q%x = -p%x
    q%y = p%y
  end function mirror
end module shapes
program main
  use shapes
  type(point) :: p
  p = mirror(point(1.0, 2.0))
  print '(2f5.1)', p%x, p%y
end program main
