!> feature: Structures that point at one another, as in a list
!> standard: Fortran 90
!> area: Pointers
!> status: not yet
!> order: 1010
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
