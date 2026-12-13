!> feature: Derived types: defined, declared, their components read and set
!> standard: Fortran 90
!> area: Derived types
!> status: not yet
!> order: 660
program main
  type point
    real :: x, y
  end type point
  type(point) :: p
  p%x = 1.5
  p%y = 2.5
  print '(2f5.1)', p%x, p%y
end program main
