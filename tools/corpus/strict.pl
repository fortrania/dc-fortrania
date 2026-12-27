# Sets the scaffolded host's kernel to the plain loop's bits, as the reference compiler's inline MATMUL gives.
local $/; my $f = shift; open my $h, '<', $f or die; my $s = <$h>; close $h;
$s =~ s/using var context = new FortranContext\(FortranContextOptions\.Standalone,/var options = FortranContextOptions.Standalone;\n        options.Kernel.ArithmeticAccuracy = Dracocephalum.Numerics.ArithmeticAccuracy.Basic;\n        using var context = new FortranContext(options,/ or die "nf";
open $h, '>', $f or die; print $h $s; close $h;
