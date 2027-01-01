!> feature: `GAMMA`, the gamma function
!> standard: Fortran 2008
!> area: Intrinsic procedures
!> status: done
!> order: 1617
program main
  double precision :: x
  real :: r
  x = 0.5d0
  r = 4.5
  print '(2f14.6)', gamma ( x ), gamma ( r )
  print '(f14.1)', gamma ( 11.0d0 )
end program main
