!> feature: The `PURE` prefix on a procedure that is called for one value
!> standard: Fortran 95
!> area: Procedures
!> status: not yet
!> order: 1400
program main
  integer :: twice
  print '(i3)', twice(4)
end program main
pure function twice(k) result(n)
  integer, intent(in) :: k
  integer :: n
  n = 2 * k
end function twice
