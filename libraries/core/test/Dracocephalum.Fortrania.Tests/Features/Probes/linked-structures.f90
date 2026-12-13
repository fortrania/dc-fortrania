program main
  type node
    integer :: value
    type(node), pointer :: next
  end type node
  type(node), pointer :: head
  allocate (head)
  head%value = 1
  nullify (head%next)
  print '(i3)', head%value
end program main
