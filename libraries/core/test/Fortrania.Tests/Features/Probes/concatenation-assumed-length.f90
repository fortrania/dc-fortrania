!> feature: Concatenation with an operand of assumed length, wherever a value may stand
!> standard: Fortran 90
!> area: Expressions
!> status: done
!> order: 595
program main
  call show ( 'data.txt  ' )
end program main

subroutine show ( name )
  character(len=*) :: name
  print '(a)', 'file "' // trim ( name ) // '"'
  if ( name // '!' == 'data.txt  !' ) print '(a,i3)', 'length', len ( '<' // name // '>' )
end subroutine show
