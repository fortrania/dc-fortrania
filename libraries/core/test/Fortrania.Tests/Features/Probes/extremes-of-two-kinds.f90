!> feature: `MAX`, `MIN` and `MOD` of whole numbers of two sizes or reals of two precisions
!> standard: Extensions to Fortran 90 in wide use
!> area: Intrinsic procedures
!> status: done
!> order: 1474
program main
  double precision :: d
  integer(kind=8) :: k
  d = 1.25d0
  k = 10000000000_8
  print '(f6.2,i12,i3)', min ( d, 2.0 ), max ( k, 3 ), mod ( k, 3 )
end program main
