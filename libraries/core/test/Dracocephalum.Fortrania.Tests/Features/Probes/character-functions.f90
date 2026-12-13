!> feature: Text: `TRIM`, `ADJUSTL`, `ADJUSTR`, `REPEAT`, `SCAN`, `VERIFY`, `ACHAR`, `IACHAR`, and `INDEX` from the back
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: not yet
!> order: 1290
program main
  character(len=8) :: w
  w = '  ab'
  print '(5a,2i3)', '[', trim(adjustl(w)), '|', repeat('x', 3), ']', scan('hello', 'l'), iachar('A')
end program main
