!> feature: Structure constructors, and assignment of a whole structure
!> standard: Fortran 90
!> area: Derived types
!> status: not yet
!> order: 670
program main
  type point
    real :: x, y
  end type point
  type(point) :: p, q
  p = point(1.5, 2.5)
  q = p
  print '(2f5.1)', q%x, q%y
end program main
