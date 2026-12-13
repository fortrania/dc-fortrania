!> feature: A `DO` that names a label, ended by an `END DO` that has it
!> standard: Fortran 90
!> area: Control
!> status: done
!> order: 770
program main
  integer :: i, n
  n = 0
  do 10 i = 1, 3
    n = n + i
10 end do
  print '(i3)', n
end program main
