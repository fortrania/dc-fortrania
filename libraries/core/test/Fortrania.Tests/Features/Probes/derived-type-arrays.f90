!> feature: Arrays of structures, structures in structures, and array components
!> standard: Fortran 90
!> area: Derived types
!> status: not yet
!> order: 680
program main
  type point
    real :: x, y
  end type point
  type line
    type(point) :: ends(2)
    integer :: tag
  end type line
  type(line) :: l(2)
  l(2)%ends(1)%x = 4.0
  l(2)%tag = 9
  print '(f5.1,i3)', l(2)%ends(1)%x, l(2)%tag
end program main
