#!/usr/bin/perl
# Writes what a run of a corpus found as a page: how many tests came to
# each stage, those that took the reference's program longest, and every
# test that did not write what the reference's writes, with why.
# Usage: summary.pl <results.tsv>, the lines one.sh prints.
use strict; use warnings;
my @rows = map { chomp; [split /\t/, $_, 4] } grep { /\S/ } <>;
my %count; $count{$_->[1]}++ for @rows;
my @stages = qw(same differs run build translate ref link);
print "## What the corpus found\n\n";
printf "%d tests.\n\n", scalar @rows;
print "| Stage | Tests |\n|---|---|\n";
printf "| %s | %d |\n", $_, $count{$_} // 0 for @stages;
print "\n`same` is the translation writing what the reference compiler's program writes; each other stage is how far a test came.\n";
my @slow = grep { $_->[2] >= 5 } sort { $b->[2] <=> $a->[2] } @rows;
if (@slow) {
  print "\n## The reference's program took five seconds or more\n\n| Test | Seconds |\n|---|---|\n";
  printf "| `%s` | %d |\n", $_->[0], $_->[2] for @slow;
}
for my $stage (grep { $_ ne 'same' } @stages) {
  my @of = grep { $_->[1] eq $stage } @rows or next;
  print "\n## $stage\n\n| Test | What |\n|---|---|\n";
  for my $row (@of) { (my $what = $row->[3] // '') =~ s/\|/\\|/g; printf "| `%s` | %s |\n", $row->[0], $what; }
}
