!> feature: The modules of IEEE arithmetic, as `IEEE_IS_NAN`
!> standard: Fortran 2003
!> area: Intrinsic modules
!> status: not yet
!> order: 1480
program main
  use ieee_arithmetic
  real :: x
  x = 1.0
  print '(l2)', ieee_is_nan(x)
end program main
