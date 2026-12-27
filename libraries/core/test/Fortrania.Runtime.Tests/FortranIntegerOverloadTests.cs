using System.Reflection;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Holds the runtime to a form for whole numbers of 64 bits wherever it
/// has one for those of 32 beside one for reals. C# gives a
/// <see langword="long"/> to a parameter that is a <see langword="float"/>
/// where there is none of its own, and says nothing: a translation that
/// passed one would compile, and work its value out as a real.
/// </summary>
public class FortranIntegerOverloadTests
{
    [Fact]
    public void Runtime_WhenAMethodTakesAWholeNumberOrAReal_ShouldTakeAWholeNumberOf64BitsToo()
    {
        // Arrange: the public methods of the runtime, by their type, their
        // name and how many parameters they have.
        var groups = typeof(Fortran).Assembly.GetExportedTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(method => !method.IsSpecialName)
            .GroupBy(method => (method.DeclaringType, method.Name, method.GetParameters().Length));

        // Act: a place among the parameters that one method takes as a
        // whole number of 32 bits and another as a real, and none as a
        // whole number of 64.
        var missing = new List<string>();
        var held = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in groups)
        {
            for (var place = 0; place < group.Key.Length; place++)
            {
                var taken = group.Select(method => method.GetParameters()[place].ParameterType).ToHashSet();
                if (!taken.Contains(typeof(int)) || !(taken.Contains(typeof(float)) || taken.Contains(typeof(double))))
                {
                    continue;
                }

                held.Add($"{group.Key.DeclaringType?.Name}.{group.Key.Name}");
                if (!taken.Contains(typeof(long)))
                {
                    missing.Add($"{group.Key.DeclaringType?.Name}.{group.Key.Name}, parameter {place + 1} of {group.Key.Length}");
                }
            }
        }

        // Assert: none is missing, and the methods known to be of this
        // kind were among those looked at, so that the search finds what
        // it is for.
        missing.ShouldBeEmpty();
        held.ShouldContain("Fortran.Pow");
        held.ShouldContain("Fortran.Arg");
        held.ShouldContain("FormattedWriter.Write");
        held.ShouldContain("ListWriter.Write");
    }
}
