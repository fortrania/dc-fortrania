! Characters and an integer that share their storage: the number the
! integer reads from the characters' bytes.
program equivalence_probe
  implicit none
  character(len=4) :: text
  integer :: number
  equivalence (text, number)

  text = 'ABCD'
  print '(a,1x,z8.8)', 'equivalence', number
end program equivalence_probe
