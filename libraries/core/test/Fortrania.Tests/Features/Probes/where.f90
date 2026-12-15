!> feature: `WHERE`, as a statement and as a block with `ELSEWHERE`
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 830
program main
  real :: a(4)
  a = (/ 1.0, -2.0, 3.0, -4.0 /)
  where (a < 0.0) a = 0.0
  where (a > 2.0)
    a = 10.0
  elsewhere
    a = -1.0
  end where
  print '(4f6.1)', a
end program main
