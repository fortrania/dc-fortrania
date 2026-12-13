!> feature: Bits: `IAND`, `IOR`, `IEOR`, `NOT` and `ISHFT`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: done
!> order: 1310
program main
  print '(5i5)', iand(12, 10), ior(12, 10), ieor(12, 10), ishft(1, 4), not(0)
end program main
