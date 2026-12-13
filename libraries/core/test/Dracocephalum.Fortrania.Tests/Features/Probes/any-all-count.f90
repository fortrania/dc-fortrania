!> feature: `ANY`, `ALL` and `COUNT`
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 960
program main
  integer :: a(4), n
  logical :: p, q
  a(1) = 1
  a(2) = 5
  a(3) = 2
  a(4) = 8
  p = any(a > 7)
  q = all(a > 1)
  n = count(a > 1)
  print '(2l2,i3)', p, q, n
end program main
