program main
  double precision :: d
  print '(i12,2i4,es12.4)', huge(1), digits(d), radix(d), epsilon(1.0)
  print '(2i5)', maxexponent(d), minexponent(d)
end program main
