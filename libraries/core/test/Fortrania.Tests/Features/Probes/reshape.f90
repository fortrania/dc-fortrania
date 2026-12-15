!> feature: `RESHAPE`
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 950
program main
  integer :: a(2,3), v(6), i
  do i = 1, 6
    v(i) = i
  end do
  a = reshape(v, (/ 2, 3 /))
  print '(6i2)', a
end program main
