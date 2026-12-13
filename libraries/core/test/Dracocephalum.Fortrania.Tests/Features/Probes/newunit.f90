!> feature: `NEWUNIT=`, and `G0` editing
!> standard: Fortran 2008
!> area: Input and output
!> status: not yet
!> order: 1630
program main
  integer :: u
  open (newunit=u, status='scratch')
  close (u)
  print '(a)', 'ok'
end program main
