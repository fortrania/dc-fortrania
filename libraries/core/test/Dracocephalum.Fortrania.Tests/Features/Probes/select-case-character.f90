program main
  character(len=3) :: w
  w = 'yes'
  select case (w)
  case ('no')
    print '(a)', 'n'
  case ('yes')
    print '(a)', 'y'
  end select
end program main
