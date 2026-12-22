      ! A library's product. A block of a larger array is given as it
      ! lies, with the rows its array has from a column to the next,
      ! which is what the routine's leading dimension is for. Rows that
      ! lie apart it has no way to be told of: they are given as
      ! sections, which the compiler brings together before the call
      ! and at every call, as it does for any routine of FORTRAN 77.
      if (ls == 1 .and. rs == 1) then
        call dgemm('N', 'N', rows, columns, shared, 1.0_dp, a, size(a, 1), b, size(b, 1), 0.0_dp, c, rows)
      else
        call dgemm('N', 'N', rows, columns, shared, 1.0_dp, a(lf:ll:ls, :), rows, b(rf:rl:rs, :), shared, 0.0_dp, c, rows)
      end if
