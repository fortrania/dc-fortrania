program main
  character(len=8) :: d
  call date_and_time(d)
  print '(l2)', d(1:1) == '2'
end program main
