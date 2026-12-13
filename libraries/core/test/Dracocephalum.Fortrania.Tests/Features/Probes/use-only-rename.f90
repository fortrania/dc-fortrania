!> feature: `USE` with `ONLY` and with names changed, `=>`
!> standard: Fortran 90
!> area: Modules
!> status: done
!> order: 1160
module limits
  integer, parameter :: n = 4, m = 5
end module limits
program main
  use limits, only: k => n
  print '(i3)', k
end program main
