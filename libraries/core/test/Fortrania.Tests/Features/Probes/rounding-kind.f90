!> feature: A function that rounds, given the kind of what it gives: `NINT(X, KIND=k)`, and `FLOOR`, `CEILING`, `AINT`, `ANINT`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: in part
!> note: `FLOOR` and `CEILING` give a whole number of the default kind; of 64 bits not yet.
!> order: 1275
program main
  integer(kind=8) :: k
  k = nint ( 3.0d10 + 0.6d0, kind = 8 )
  print '(2i4,i12,f6.1)', nint ( 2.5, kind = 4 ), floor ( -3.5d0, kind = 4 ), k, anint ( 2.5d0, kind = 4 )
end program main
