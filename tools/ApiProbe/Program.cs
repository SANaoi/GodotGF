// Reflective API probe for a GodotSharp build.
//
// The port must only use Godot APIs that actually exist in the targeted
// GodotSharp version, and CI here has no editor integration to check that.
// This tool dumps real signatures straight out of GodotSharp.dll.
//
// usage:
//   dotnet run --project tools/ApiProbe -- list <TypeFullName> [filter]
//   dotnet run --project tools/ApiProbe -- search <substring>
//   dotnet run --project tools/ApiProbe -- enums <TypeFullName>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

internal static class Program
{
    private static Assembly s_Godot;

    private static int Main(string[] args)
    {
        string dll = Environment.GetEnvironmentVariable("GODOTSHARP_DLL");
        if (string.IsNullOrEmpty(dll))
        {
            dll = FindGodotSharp();
        }

        if (dll == null || !File.Exists(dll))
        {
            Console.Error.WriteLine("GodotSharp.dll not found. Set GODOTSHARP_DLL.");
            return 2;
        }

        s_Godot = Assembly.LoadFrom(dll);
        Console.WriteLine($"# {dll}");
        Console.WriteLine($"# {s_Godot.GetName().Name} {s_Godot.GetName().Version}");

        if (args.Length == 0)
        {
            Console.Error.WriteLine("usage: list <type> [filter] | search <substring> | enums <type>");
            return 2;
        }

        switch (args[0])
        {
            case "list":
                List(args[1], args.Length > 2 ? args[2] : null);
                break;
            case "search":
                Search(args[1]);
                break;
            case "enums":
                Enums(args[1]);
                break;
            default:
                Console.Error.WriteLine($"unknown command {args[0]}");
                return 2;
        }

        return 0;
    }

    private static string FindGodotSharp()
    {
        // walk up from the working directory looking for the restored package
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null)
        {
            foreach (string candidate in new[]
                     {
                         Path.Combine(dir.FullName, ".nuget", "packages", "godotsharp"),
                         Path.Combine(dir.FullName, "packages", "godotsharp"),
                     })
            {
                if (!Directory.Exists(candidate))
                {
                    continue;
                }

                string dll = Directory.GetFiles(candidate, "GodotSharp.dll", SearchOption.AllDirectories)
                    .OrderByDescending(p => p)
                    .FirstOrDefault();
                if (dll != null)
                {
                    return dll;
                }
            }

            dir = dir.Parent;
        }

        return null;
    }

    private static Type FindType(string fullName)
    {
        Type t = s_Godot.GetType(fullName, false);
        if (t != null)
        {
            return t;
        }

        try
        {
            return s_Godot.GetExportedTypes().FirstOrDefault(x => x.FullName == fullName);
        }
        catch (ReflectionTypeLoadException e)
        {
            return e.Types.FirstOrDefault(x => x != null && x.FullName == fullName);
        }
    }

    private static IEnumerable<Type> AllTypes()
    {
        try
        {
            return s_Godot.GetExportedTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            return e.Types.Where(x => x != null);
        }
    }

    private static void List(string typeName, string filter)
    {
        Type type = FindType(typeName);
        if (type == null)
        {
            Console.WriteLine($"! type not found: {typeName}");
            return;
        }

        Console.WriteLine($"## {type.FullName} : {type.BaseType?.FullName}");
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static |
                                   BindingFlags.DeclaredOnly;

        foreach (PropertyInfo p in type.GetProperties(flags).OrderBy(x => x.Name))
        {
            if (filter != null && !p.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Console.WriteLine($"  prop {Friendly(p.PropertyType)} {p.Name} {{ {(p.CanRead ? "get; " : string.Empty)}{(p.CanWrite ? "set; " : string.Empty)}}}");
        }

        foreach (FieldInfo f in type.GetFields(flags).OrderBy(x => x.Name))
        {
            if (filter != null && !f.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Console.WriteLine($"  field {(f.IsStatic ? "static " : string.Empty)}{Friendly(f.FieldType)} {f.Name}");
        }

        foreach (EventInfo ev in type.GetEvents(flags).OrderBy(x => x.Name))
        {
            if (filter != null && !ev.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Console.WriteLine($"  event {Friendly(ev.EventHandlerType)} {ev.Name}");
        }

        foreach (ConstructorInfo c in type.GetConstructors(flags).OrderBy(x => x.GetParameters().Length))
        {
            if (filter != null && !type.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Console.WriteLine($"  ctor ({string.Join(", ", c.GetParameters().Select(Param))})");
        }

        foreach (MethodInfo m in type.GetMethods(flags)
                     .Where(x => !x.IsSpecialName)
                     .OrderBy(x => x.Name)
                     .ThenBy(x => x.GetParameters().Length))
        {
            if (filter != null && !m.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Console.WriteLine($"  {(m.IsStatic ? "static " : string.Empty)}{Friendly(m.ReturnType)} {m.Name}({string.Join(", ", m.GetParameters().Select(Param))})");
        }
    }

    private static void Enums(string typeName)
    {
        Type type = FindType(typeName);
        if (type == null || !type.IsEnum)
        {
            Console.WriteLine($"! enum not found: {typeName}");
            return;
        }

        foreach (string name in Enum.GetNames(type))
        {
            Console.WriteLine($"  {name} = {Convert.ToInt64(Enum.Parse(type, name))}");
        }
    }

    private static void Search(string substring)
    {
        foreach (Type t in AllTypes().OrderBy(x => x.FullName))
        {
            if (t.FullName != null && t.FullName.Contains(substring, StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine($"type {t.FullName}");
                continue;
            }

            try
            {
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (m.Name.Contains(substring, StringComparison.OrdinalIgnoreCase))
                    {
                        Console.WriteLine($"  {t.FullName}.{m.Name}({string.Join(", ", m.GetParameters().Select(Param))})");
                    }
                }
            }
            catch (Exception)
            {
                // ignore types whose metadata cannot be read
            }
        }
    }

    private static string Param(ParameterInfo p)
    {
        string suffix = p.HasDefaultValue
            ? $" = {(p.DefaultValue == null ? "null" : p.DefaultValue.ToString())}"
            : string.Empty;
        return $"{Friendly(p.ParameterType)} {p.Name}{suffix}";
    }

    private static string Friendly(Type t)
    {
        if (t == null)
        {
            return "?";
        }

        if (t.IsByRef)
        {
            return "ref " + Friendly(t.GetElementType());
        }

        if (t.IsArray)
        {
            return Friendly(t.GetElementType()) + "[]";
        }

        if (!t.IsGenericType)
        {
            return t.Name;
        }

        string name = t.Name.Split('`')[0];
        return $"{name}<{string.Join(", ", t.GetGenericArguments().Select(Friendly))}>";
    }
}
