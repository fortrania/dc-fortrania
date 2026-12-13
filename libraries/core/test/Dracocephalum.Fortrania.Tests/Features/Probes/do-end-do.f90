!> feature: `DO` ended by `END DO`, with `EXIT` and `CYCLE`
!> standard: Fortran 90
!> area: Control
!> status: done
!> order: 710
program main
  integer :: i, n
  n = 0
  do i = 1, 10
    if (mod(i, 2) == 0) cycle
    if (i > 7) exit
    n = n + i
  end do
  print '(i4)', n
end program main
