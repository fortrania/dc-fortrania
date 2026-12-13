!> feature: A `DO` with no control, which `EXIT` leaves
!> standard: Fortran 90
!> area: Control
!> status: not yet
!> order: 730
program main
  integer :: i
  i = 0
  do
    i = i + 1
    if (i > 9) exit
  end do
  print '(i4)', i
end program main
