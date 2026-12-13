!> feature: `LEN_TRIM`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: done
!> order: 1300
program main
  character(len=8) :: w
  w = 'abc'
  print '(i3)', len_trim(w)
end program main
