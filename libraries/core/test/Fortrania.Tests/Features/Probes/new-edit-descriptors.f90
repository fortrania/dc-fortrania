!> feature: The edit descriptors `B`, `O`, `Z`, `ES` and `EN`
!> standard: Fortran 90
!> area: Input and output
!> status: done
!> order: 1200
!> variances: io-en-near-a-power-of-ten, io-z-of-64-bits-no-digits
program main
  print '(b8,1x,o4,1x,z4,es12.3,en12.3)', 10, 15, 255, 1234.5, 1234.5
end program main
