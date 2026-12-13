!> feature: Internal procedures that use nothing of the unit they stand in
!> standard: Fortran 90
!> area: Procedures
!> status: done
!> order: 1020
!> note: Written as a procedure beside the unit.
program main
  print '(i3)', twice(4)
contains
  integer function twice(k)
    integer :: k
    twice = 2 * k
  end function twice
end program main
