!> feature: `PUBLIC` and `PRIVATE`
!> standard: Fortran 90
!> area: Modules
!> status: not yet
!> order: 1170
module sizes
  private
  integer, parameter, public :: n = 4
  integer, parameter :: hidden = 5
end module sizes
program main
  use sizes
  print '(i3)', n
end program main
