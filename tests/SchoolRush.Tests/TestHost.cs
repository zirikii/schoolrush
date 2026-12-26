using System.Reflection;
using Xunit;

namespace SchoolRush.Tests;

public static class TestHost
{
    public static int Main()
    {
        var failed = 0;
        var passed = 0;
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes().Where(t => t.IsClass && !t.IsAbstract && System.Text.RegularExpressions.Regex.IsMatch(t.Name, Environment.GetEnvironmentVariable("ONLY") ?? "")))
        {
            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                if (method.GetCustomAttribute<FactAttribute>() == null) continue;
                var name = $"{type.Name}.{method.Name}";
                try
                {
                    var instance = Activator.CreateInstance(type);
                    method.Invoke(instance, null);
                    Console.WriteLine($"PASS {name}");
                    passed++;
                }
                catch (TargetInvocationException ex)
                {
                    failed++;
                    Console.WriteLine($"FAIL {name}");
                    Console.WriteLine(ex.InnerException ?? ex);
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.WriteLine($"FAIL {name}");
                    Console.WriteLine(ex);
                }
            }
        }

        Console.WriteLine($"Passed: {passed}  Failed: {failed}");
        return failed == 0 ? 0 : 1;
    }
}
