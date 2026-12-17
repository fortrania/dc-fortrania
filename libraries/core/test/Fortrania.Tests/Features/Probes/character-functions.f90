!> feature: Text: `TRIM`, `ADJUSTL`, `ADJUSTR`, `REPEAT`, `SCAN`, `VERIFY`, `ACHAR`, `IACHAR`, and `INDEX` from the back
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: in part
!> order: 1290
!> note: All but `REPEAT`, whose length its arguments give, as a function's of the program's own will.
program main
  character(len=8) :: w
  w = '  ab'
  print '(7a,4i3)', '[', trim(adjustl(w)), '|', adjustr(w), '|', achar(120), ']', &
    scan('hello', 'l'), verify('hello', 'he'), index('hello', 'l', .true.), iachar('A')
end program main
