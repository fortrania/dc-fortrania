!> feature: An array section passed to a procedure, where it lies or as a copy brought back
!> standard: Fortran 90
!> area: Arrays
!> status: done
!> order: 795
program main
  integer :: a(6), i
  do i = 1, 6
    a(i) = i
  end do
  call double ( a(2:4), 3 )
  call double ( a(1:5:2), 3 )
  print '(6i3)', a
end program main
subroutine double ( v, n )
  integer :: n, v(n)
  v = 2 * v
end subroutine double
