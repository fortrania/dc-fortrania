!> feature: Conditional expressions, `( c ? a : b )`
!> standard: Fortran 2023
!> area: Expressions
!> status: not yet
!> order: 1670
program main
  integer :: i
  i = 3
  print '(i3)', (i > 2 ? 10 : 20)
end program main
