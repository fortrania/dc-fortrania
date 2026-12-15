!> feature: Binary, octal and hexadecimal constants in `DATA`
!> standard: Fortran 90
!> area: Expressions
!> status: not yet
!> order: 600
program main
  integer :: i, j, k
  data i / b'1010' /, j / o'17' /, k / z'ff' /
  print '(3i5)', i, j, k
end program main
