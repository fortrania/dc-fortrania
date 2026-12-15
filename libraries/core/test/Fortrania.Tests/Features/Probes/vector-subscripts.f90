!> feature: Vector subscripts, an array of places as a subscript
!> standard: Fortran 90
!> area: Arrays
!> status: not yet
!> order: 840
program main
  integer :: a(5), k(3), b(3)
  a(1) = 10
  a(2) = 20
  a(3) = 30
  a(4) = 40
  a(5) = 50
  k(1) = 5
  k(2) = 1
  k(3) = 3
  b = a(k)
  print '(3i4)', b
end program main
