!> feature: `IMPLICIT NONE (EXTERNAL)`, and `ERROR STOP` in a pure procedure
!> standard: Fortran 2018
!> area: Declarations
!> status: not yet
!> order: 1660
program main
  implicit none (type, external)
  print '(a)', 'ok'
end program main
