!> feature: `RECURSIVE` functions
!> standard: Fortran 90
!> area: Procedures
!> status: not yet
!> order: 1060
program main
  integer :: fact
  print '(i5)', fact(5)
end program main
recursive function fact(n) result(f)
  integer :: n, f
  if (n <= 1) then
    f = 1
  else
    f = n * fact(n - 1)
  end if
end function fact
