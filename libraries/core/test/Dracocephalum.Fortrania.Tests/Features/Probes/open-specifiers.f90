program main
  open (21, status='scratch', action='readwrite', position='rewind')
  write (21, '(i3)') 7
  close (21)
  print '(a)', 'ok'
end program main
