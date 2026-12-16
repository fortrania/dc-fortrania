!> feature: Arguments given by name
!> standard: Fortran 90
!> area: Procedures
!> status: in part
!> order: 1090
!> note: For the subroutines of the language, `DATE_AND_TIME`, `SYSTEM_CLOCK` and `CPU_TIME`; not yet for a procedure of the program, which wants its interface told.
program main
  integer :: rate, values(8)
  call system_clock(count_rate=rate)
  call date_and_time(values=values)
  print '(2l2)', rate > 0, values(1) > 2000
end program main
