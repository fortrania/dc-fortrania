!> feature: `DO WHILE`
!> standard: Fortran 90
!> area: Control
!> status: done
!> order: 720
program main
  integer :: i
  i = 0
  do while (i < 5)
    i = i + 2
  end do
  print '(i4)', i
end program main
