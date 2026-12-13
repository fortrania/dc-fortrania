program main
  integer :: a(4), i
  forall (i = 1:4) a(i) = i * i
  print '(4i4)', a
end program main
