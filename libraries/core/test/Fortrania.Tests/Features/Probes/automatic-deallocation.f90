!> feature: An allocatable array of a routine given back when the routine is left
!> standard: Fortran 95
!> area: Arrays
!> status: done
!> order: 1370
program main
  call work
  call work
  print '(a)', 'ok'
end program main
subroutine work
  real, allocatable :: a(:)
  allocate (a(3))
  a(1) = 1.0
end subroutine work
