!> feature: `INTERFACE` blocks that describe a procedure of another unit
!> standard: Fortran 90
!> area: Procedures
!> status: not yet
!> order: 1100
program main
  interface
    subroutine set(k, n)
      integer, intent(in) :: k
      integer, intent(out) :: n
    end subroutine set
  end interface
  integer :: n
  call set(3, n)
  print '(i3)', n
end program main
subroutine set(k, n)
  integer, intent(in) :: k
  integer, intent(out) :: n
  n = k + 1
end subroutine set
