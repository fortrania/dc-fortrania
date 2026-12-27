#!/usr/bin/perl
# Writes a patch for each test of a corpus that draws random numbers and
# never puts a seed: one statement that puts one, before the first statement
# of its main program. The reference compiler's library and the runtime give
# the same numbers for the same seed, so a test that has it writes the same
# under both, where without it not even two runs of the reference agree.
#
# Usage: make-seed-patches.pl <corpus root> <folder of patches>
# A patch is NAME.seed.patch, for the test NAME, written anew each time;
# what it adds is the two lines below and nothing else. A test is taken where
# its own file, or a library it links, calls RANDOM_NUMBER and none of them
# puts a seed; one whose main program does not begin with the call that
# these tests begin with is left alone, and named.
use strict; use warnings;
my ($root, $out) = @ARGV; die "usage: make-seed-patches.pl <corpus> <patches>\n" unless $out && -d $root && -d $out;
# A named constant and the call that puts it: a declaration may stand here,
# since the call these tests begin with is their first statement.
my $line = "  integer, parameter :: seed_of_the_run(8) = (/ 11, 22, 33, 44, 55, 66, 77, 88 /)\n"
         . "  call random_seed ( put = seed_of_the_run )\n";
sub slurp { open my $h, '<', $_[0] or return ''; binmode $h; local $/; <$h> }
sub code { join "\n", grep { !/^\s*!/ } split /\n/, $_[0] }
opendir my $d, $root or die; my @tests = sort grep { /_test$/ && -f "$root/$_/$_.f90" } readdir $d; closedir $d;
unlink glob "$out/*.seed.patch";
my ($made, @odd) = (0);
for my $name (@tests) {
  my $file = "$root/$name/$name.f90"; my $text = slurp($file);
  (my $own = $name) =~ s/_test$//; my @libs = -d "$root/$own" ? ($own) : ();
  my $sh = slurp("$root/$name/$name.sh"); push @libs, $1 while $sh =~ m{/lib/(\w+)\.o}g;
  my $all = code(join "\n", $text, map { slurp("$root/$_/$_.f90") } @libs);
  next unless $all =~ /\brandom_number\b/i;
  next if $all =~ /\brandom_seed\s*\([^)]*\bput\b/i;
  my @l = split /(?<=\n)/, $text;
  my ($program) = grep { $l[$_] =~ /^\s*program\s+\w+/i } 0 .. $#l;
  my ($first) = grep { $l[$_] =~ /^\s*call\s+timestamp\s*\(\s*\)\s*$/i } 0 .. $#l;
  my ($unit) = grep { $l[$_] =~ /^\s*(?:subroutine|(?:[\w ()=*]+\s+)?function)\s+\w+/i && $l[$_] !~ /^\s*!/ } 0 .. $#l;
  unless (defined $program && defined $first && $first > $program && (!defined $unit || $first < $unit)) { push @odd, $name; next; }
  # A unified diff of the one line, with three lines around it.
  my ($from, $to) = (($first - 3 < 0 ? 0 : $first - 3), ($first + 2 > $#l ? $#l : $first + 2));
  my $before = $first - $from; my $count = $to - $from + 1;
  open my $p, '>', "$out/$name.seed.patch" or die; binmode $p;
  print $p "A seed for the random numbers, put before the program's first statement, so that\n",
           "the test writes the same under the reference compiler and in its translation.\n",
           "Written by tools/corpus/make-seed-patches.pl. This patch is offered under the MIT\n",
           "license, which is the license of the file it changes; LICENSE, in the folder\n",
           "above, has its text.\n\n";
  print $p "--- a/$name/$name.f90\n+++ b/$name/$name.f90\n";
  printf $p "\@\@ -%d,%d +%d,%d \@\@\n", $from + 1, $count, $from + 1, $count + 2;
  print $p " $l[$_]" for $from .. $first - 1;
  print $p "+$_" for split /(?<=\n)/, $line;
  print $p " $l[$_]" for $first .. $to;
  close $p; $made++;
}
print "$made patches written", (@odd ? "; left alone: @odd" : ''), "\n";
