!> feature: Input and output that does not end the record, `ADVANCE='NO'`
!> standard: Fortran 90
!> area: Input and output
!> status: done
!> order: 1190
program main
  write (*, '(a)', advance='no') 'one '
  write (*, '(a)') 'two'
end program main
