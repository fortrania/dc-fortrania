!> feature: Coarrays
!> standard: Fortran 2008
!> area: Parallel programs
!> status: not yet
!> order: 1570
program main
  integer :: a[*]
  a = this_image()
  print '(i3)', a
end program main
