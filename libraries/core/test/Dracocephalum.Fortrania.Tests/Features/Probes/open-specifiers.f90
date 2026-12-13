!> feature: `OPEN` with `POSITION=`, `ACTION=`, `STATUS='REPLACE'`, `DELIM=` and `PAD=`
!> standard: Fortran 90
!> area: Input and output
!> status: not yet
!> order: 1210
program main
  open (21, status='scratch', action='readwrite', position='rewind')
  write (21, '(i3)') 7
  close (21)
  print '(a)', 'ok'
end program main
