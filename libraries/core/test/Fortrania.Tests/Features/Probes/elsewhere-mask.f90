!> feature: `ELSEWHERE` with a mask of its own
!> standard: Fortran 95
!> area: Arrays
!> status: done
!> order: 1365
program main
  real :: a(4), b(4)
  a = (/ 1.0, -2.0, 3.0, -4.0 /)
  where ( a > 2.0 )
    b = 2.0
  elsewhere ( a > 0.0 )
    b = 1.0
  elsewhere
    b = 0.0
  end where
  print '(4f6.1)', b
end program main
