program main
  character(len=8) :: w
  w = '  ab'
  print '(5a,2i3)', '[', trim(adjustl(w)), '|', repeat('x', 3), ']', scan('hello', 'l'), iachar('A')
end program main
