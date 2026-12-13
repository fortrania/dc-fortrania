!> feature: Declarations with `::` and attributes: `DIMENSION`, `PARAMETER`, `SAVE`, `EXTERNAL`, `INTRINSIC`
!> standard: Fortran 90
!> area: Declarations
!> status: done
!> order: 610
program main
  integer, parameter :: n = 3
  real, dimension(n) :: x
  integer, save :: kept
  x = 1.5
  kept = n
  print '(3f5.1,i3)', x, kept
end program main
