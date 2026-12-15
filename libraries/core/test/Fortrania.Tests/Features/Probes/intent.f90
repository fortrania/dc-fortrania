!> feature: `INTENT(IN)`, `INTENT(OUT)` and `INTENT(INOUT)`
!> standard: Fortran 90
!> area: Procedures
!> status: done
!> order: 1070
program main
  integer :: n
  call set(3, n)
  print '(i3)', n
end program main
subroutine set(k, n)
  integer, intent(in) :: k
  integer, intent(out) :: n
  n = k + 1
end subroutine set
