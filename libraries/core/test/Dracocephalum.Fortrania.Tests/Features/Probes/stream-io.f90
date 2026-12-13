program main
  open (31, status='scratch', access='stream', form='unformatted')
  write (31) 5
  close (31)
  print '(a)', 'ok'
end program main
