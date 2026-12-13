!> feature: `DATE_AND_TIME`
!> standard: Fortran 90
!> area: Intrinsic procedures
!> status: done
!> order: 1330
program main
  character(len=8) :: d
  call date_and_time(d)
  print '(l2)', d(1:1) == '2'
end program main
