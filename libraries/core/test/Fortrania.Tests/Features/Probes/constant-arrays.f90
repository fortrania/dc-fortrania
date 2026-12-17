!> feature: Named constants that are arrays, `INTEGER, PARAMETER :: P(3) = (/ 2, 3, 5 /)`, of more than one dimension by `RESHAPE`
!> standard: Fortran 90
!> area: Declarations
!> status: done
!> order: 625
program main
  character ( len = 3 ), parameter :: day(2) = (/ 'Mon', 'Tue' /)
  integer, parameter :: primes(3) = (/ 2, 3, 5 /)
  real, parameter :: grid(2,2) = reshape ( (/ 1.0, 2.0, 3.0, 4.0 /), (/ 2, 2 /) )
  print '(a,1x,3i3,4f5.1)', day(2), primes, grid
end program main
