!> feature: The module `ISO_FORTRAN_ENV`: the kinds `REAL64`, `INT32` and the rest, and the units of the console
!> standard: Fortran 2003
!> area: Intrinsic modules
!> status: done
!> order: 1470
!> note: The kinds; the rest of the module is not looked at.
program main
  use iso_fortran_env, only: real64
  real(kind=real64) :: x
  x = 1.5_real64
  print '(f5.1)', x
end program main
