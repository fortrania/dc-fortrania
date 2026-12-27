!> feature: A function in the list of a `READ` or `WRITE` that itself reads or writes a character variable
!> standard: Fortran 2003
!> area: Input and output
!> status: in part
!> order: 1555
!> note: Not yet inside a formatted statement that names a record by `REC=`; inside every other `READ` or `WRITE`.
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
