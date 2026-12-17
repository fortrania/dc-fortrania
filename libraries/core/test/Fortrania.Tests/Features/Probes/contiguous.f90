!> feature: `CONTIGUOUS`, and arrays of up to fifteen dimensions
!> standard: Fortran 2008
!> area: Arrays
!> status: in part
!> order: 1610
!> note: Arrays of up to fifteen dimensions; not yet the `CONTIGUOUS` attribute.
program main
  real :: a(2,2,2,2,2,2,2,2)
  a = 1.0
  print '(f5.1)', sum(a)
end program main
