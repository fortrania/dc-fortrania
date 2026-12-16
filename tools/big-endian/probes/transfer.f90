! A double precision 1 taken as two integers: which of the two holds the
! sign and the exponent.
program transfer_probe
  implicit none
  integer :: pair(2)

  pair = transfer(1.0d0, pair)
  print '(a,2(1x,z8.8))', 'transfer', pair
end program transfer_probe
