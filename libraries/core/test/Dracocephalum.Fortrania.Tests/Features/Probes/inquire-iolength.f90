!> feature: `INQUIRE` of how long a record of a list is, `IOLENGTH=`
!> standard: Fortran 90
!> area: Input and output
!> status: not yet
!> order: 1220
program main
  integer :: n
  real :: x(3)
  inquire (iolength=n) x
  print '(l2)', n > 0
end program main
