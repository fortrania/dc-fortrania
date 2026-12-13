!> feature: `CHARACTER(LEN=n)` and `CHARACTER(n)`
!> standard: Fortran 90
!> area: Declarations
!> status: done
!> order: 650
program main
  character(len=5) :: a
  character(3) :: b
  a = 'hello'
  b = a
  print '(4a)', a, '|', b, '|'
end program main
