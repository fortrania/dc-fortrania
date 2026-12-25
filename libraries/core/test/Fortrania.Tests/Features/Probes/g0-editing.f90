!> feature: `G0` editing, and a group of a format repeated without limit
!> standard: Fortran 2008
!> area: Input and output
!> status: done
!> order: 1635
!> variances: io-g0-more-digits-than-single
program main
  print '(*(g0,1x))', 1, 2.5d0, 'a', .true.
end program main
