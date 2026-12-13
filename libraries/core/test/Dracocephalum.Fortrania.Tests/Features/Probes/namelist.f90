program main
  integer :: a
  real :: b
  namelist /vals/ a, b
  character(len=40) :: line
  line = '&vals a=3, b=1.5 /'
  read (line, nml=vals)
  print '(i3,f5.1)', a, b
end program main
