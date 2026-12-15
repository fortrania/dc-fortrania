!> feature: Modules that hold variables, allocatable arrays among them, shared by what uses them
!> standard: Fortran 90
!> area: Modules
!> status: not yet
!> order: 1150
module state
  integer :: count
end module state
program main
  use state
  count = 0
  call tick
  call tick
  print '(i3)', count
end program main
subroutine tick
  use state
  count = count + 1
end subroutine tick
