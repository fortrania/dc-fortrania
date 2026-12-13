!> feature: Pointers to procedures, and abstract interfaces
!> standard: Fortran 2003
!> area: Procedures
!> status: not yet
!> order: 1520
program main
  procedure(real), pointer :: f
  intrinsic :: sin
  f => sin
  print '(f5.1)', f(0.0)
end program main
