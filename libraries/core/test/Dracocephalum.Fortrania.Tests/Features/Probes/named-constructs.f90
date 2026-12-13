!> feature: Names on `DO`, `IF` and `SELECT CASE`, and `EXIT` or `CYCLE` of a named loop
!> standard: Fortran 90
!> area: Control
!> status: not yet
!> order: 740
program main
  integer :: i, j, n
  n = 0
  outer: do i = 1, 3
    inner: do j = 1, 3
      if (j == 2) cycle outer
      n = n + 1
    end do inner
  end do outer
  print '(i4)', n
end program main
