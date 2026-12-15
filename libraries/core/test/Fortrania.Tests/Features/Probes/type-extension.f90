!> feature: Types that extend one another, and procedures bound to a type
!> standard: Fortran 2003
!> area: Objects
!> status: not yet
!> order: 1450
module shapes
  type :: shape
    real :: size
  contains
    procedure :: area
  end type shape
  type, extends(shape) :: square
  end type square
contains
  real function area(this)
    class(shape), intent(in) :: this
    area = this%size * this%size
  end function area
end module shapes
program main
  use shapes
  type(square) :: s
  s%size = 2.0
  print '(f5.1)', s%area()
end program main
