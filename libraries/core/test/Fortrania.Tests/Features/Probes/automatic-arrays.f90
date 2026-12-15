!> feature: Automatic arrays, a local array sized by an argument
!> standard: Fortran 90
!> area: Arrays
!> status: done
!> order: 850
program main
  call work(4)
end program main
subroutine work(n)
  integer :: n, i
  real :: t(n)
  do i = 1, n
    t(i) = i
  end do
  print '(f6.1)', t(n) + t(1)
end subroutine work
