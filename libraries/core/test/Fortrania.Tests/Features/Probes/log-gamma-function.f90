!> feature: `LOG_GAMMA`, the logarithm of the size of the gamma function
!> standard: Fortran 2008
!> area: Intrinsic procedures
!> status: done
!> order: 1618
program main
  double precision :: x
  real :: r
  x = 0.5d0
  r = 4.5
  print '(2f14.6)', log_gamma ( x ), log_gamma ( r )
  print '(f14.6)', log_gamma ( 11.0d0 )
end program main
