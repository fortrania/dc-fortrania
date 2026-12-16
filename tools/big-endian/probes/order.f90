! The bytes of the integer 1, lowest address first: the machine's own order,
! so that the other probes' lines can be read against it.
program order
  implicit none
  integer(1) :: bytes(4)
  integer :: i

  bytes = transfer(1, bytes)
  print '(a,4(1x,z2.2))', 'order', (bytes(i), i = 1, 4)
end program order
