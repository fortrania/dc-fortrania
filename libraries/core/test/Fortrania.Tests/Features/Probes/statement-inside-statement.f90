!> feature: A function in the list of a `READ` or `WRITE` that itself reads or writes a character variable
!> standard: Fortran 2003
!> area: Input and output
!> status: done
!> order: 1555
program main
  integer twice
  write (*, '(a,i4,a)') 'b', twice (21), 'c'
end program main
function twice (k)
  integer twice, k
  character (len=8) s
  write (s, '(i8)') 2 * k
  read (s, '(i8)') twice
end function twice
