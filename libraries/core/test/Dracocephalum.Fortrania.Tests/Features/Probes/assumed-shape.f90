!> feature: Arguments of assumed shape, `A(:,:)`, with an explicit interface
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 890
module tools
contains
  subroutine total(a, t)
    real, intent(in) :: a(:,:)
    real, intent(out) :: t
    integer :: i, j
    t = 0.0
    do j = 1, size(a, 2)
      do i = 1, size(a, 1)
        t = t + a(i, j)
      end do
    end do
  end subroutine total
end module tools
program main
  use tools
  real :: a(2,3), t
  a = 1.5
  call total(a, t)
  print '(f6.1)', t
end program main
