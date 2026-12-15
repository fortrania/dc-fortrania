!> feature: Modules that hold procedures, after `CONTAINS`
!> standard: Fortran 90
!> area: Modules
!> status: done
!> order: 1140
module helpers
contains
  integer function twice(k)
    integer :: k
    twice = 2 * k
  end function twice
end module helpers
program main
  use helpers
  print '(i3)', twice(4)
end program main
