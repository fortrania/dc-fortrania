      ! The language's own product, of whole arrays or of the sections
      ! as a program writes them.
      if (whole) then
        c = matmul(a, b)
      else
        c = matmul(a(lf:ll:ls, :), b(rf:rl:rs, :))
      end if
