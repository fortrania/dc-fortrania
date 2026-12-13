!> feature: Allocatable arrays that are saved or belong to a module
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 880
program main
  call keep
  call keep
end program main
subroutine keep
  real, allocatable, save :: a(:)
  if (.not. allocated(a)) then
    allocate (a(2))
    a = 0.0
  end if
  a(1) = a(1) + 1.0
  print '(f5.1)', a(1)
end subroutine keep
