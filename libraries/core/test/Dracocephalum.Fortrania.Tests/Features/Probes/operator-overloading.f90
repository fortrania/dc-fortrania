!> feature: Operators and assignment defined for a type, `INTERFACE OPERATOR` and `ASSIGNMENT`
!> standard: Fortran 90
!> area: Procedures
!> status: not yet
!> order: 1120
module vectors
  type vec
    real :: x, y
  end type vec
  interface operator(+)
    module procedure add
  end interface
contains
  function add(a, b) result(c)
    type(vec), intent(in) :: a, b
    type(vec) :: c
    c%x = a%x + b%x
    c%y = a%y + b%y
  end function add
end module vectors
program main
  use vectors
  type(vec) :: v
  v = vec(1.0, 2.0) + vec(3.0, 4.0)
  print '(2f5.1)', v%x, v%y
end program main
