!> feature: Stream access, `ACCESS='STREAM'`, and `FLUSH` as a statement
!> standard: Fortran 2003
!> area: Input and output
!> status: not yet
!> order: 1530
!> note: Translates; the runtime refuses the `OPEN` as the program runs.
program main
  open (31, status='scratch', access='stream', form='unformatted')
  write (31) 5
  close (31)
  print '(a)', 'ok'
end program main
