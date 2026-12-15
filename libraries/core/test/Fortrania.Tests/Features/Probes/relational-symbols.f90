!> feature: Relational operators as symbols: `==`, `/=`, `<`, `<=`, `>`, `>=`
!> standard: Fortran 90
!> area: Expressions
!> status: done
!> order: 580
program main
  integer :: i
  i = 3
  print '(6l2)', i == 3, i /= 3, i < 4, i <= 2, i > 2, i >= 3
end program main
