using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Goes through a mod's data type and everything inside it, and collects problems for <see cref="SaveDataTypeCheck"/>.
/// </summary>
internal sealed class TypeGraphWalker
{
    /// <summary>
    /// Full name of the base class of IL2CPP objects, compared by name to need no reference.
    /// </summary>
    private const string Il2CppObjectBase = "Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase";

    /// <summary>
    /// Full name of the base class of Unity's objects, compared by name to need no reference.
    /// </summary>
    private const string UnityObject = "UnityEngine.Object";

    /// <summary>
    /// Types that can be stored and contain nothing that has to be checked.
    /// </summary>
    private static readonly HashSet<Type> Leaves = new()
    {
        typeof(bool), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(char), typeof(string),
        typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan), typeof(Guid), typeof(Uri), typeof(Version),
        typeof(byte[]), typeof(object), typeof(JsonDocument),
    };

    /// <summary>
    /// The types that dictionary keys can have, besides enums.
    /// </summary>
    private static readonly HashSet<Type> KeyTypes = new()
    {
        typeof(string), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(long), typeof(ulong), typeof(Guid),
    };

    /// <summary>
    /// Selects the members the serializer looks at.
    /// </summary>
    private const BindingFlags PublicMembers = BindingFlags.Public | BindingFlags.Instance;

    /// <summary>
    /// The types seen so far, so a type that contains itself doesn't go on forever.
    /// </summary>
    private readonly HashSet<Type> _visited = new();

    /// <summary>
    /// True for classes, interfaces, and arrays, but not for string.
    /// </summary>
    /// <param name="type">The declared type of a property.</param>
    private static bool IsReferenceData(Type type)
    {
        return !type.IsValueType && type != typeof(string);
    }

    /// <summary>
    /// True when the type is or extends an IL2CPP object or a Unity object.
    /// </summary>
    /// <param name="type">The type to test.</param>
    private static bool IsGameObject(Type type)
    {
        for (Type current = type; current != null; current = current.BaseType)
        {
            if (current.FullName == Il2CppObjectBase || current.FullName == UnityObject)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when [JsonIgnore] always applies to the member, so it is never stored.
    /// </summary>
    /// <param name="member">A property or field of a data type.</param>
    private static bool IsIgnored(MemberInfo member)
    {
        return member.GetCustomAttribute<JsonIgnoreAttribute>()?.Condition == JsonIgnoreCondition.Always;
    }

    /// <summary>
    /// True for types that come with .NET.
    /// </summary>
    /// <param name="type">The type to test.</param>
    private static bool IsFromNet(Type type)
    {
        return type.Namespace == "System" || type.Namespace?.StartsWith(
            "System.",
            StringComparison.Ordinal
        ) == true;
    }

    /// <summary>
    /// True when the property has a field of its own, so it is not worked out from other members.
    /// </summary>
    /// <param name="property">A property of a data type.</param>
    private static bool HasOwnField(PropertyInfo property)
    {
        return property.DeclaringType.GetField(
            $"<{property.Name}>k__BackingField",
            BindingFlags.NonPublic | BindingFlags.Instance
        ) != null;
    }

    /// <summary>
    /// Returns the name a member is stored under: the one from [JsonPropertyName], or else its own.
    /// </summary>
    /// <param name="member">A property or field of a data type.</param>
    private static string JsonNameOf(MemberInfo member)
    {
        return member.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? member.Name;
    }

    /// <summary>
    /// True when a public property or field has the name and exact type of a constructor parameter.
    /// </summary>
    /// <param name="type">The type the constructor belongs to.</param>
    /// <param name="parameter">The parameter; its name matches in any case.</param>
    private static bool HasMemberFor(
        Type type,
        ParameterInfo parameter
    )
    {
        return type.GetProperties(PublicMembers).Any(property => property.PropertyType == parameter.ParameterType && property.Name.Equals(
            parameter.Name,
            StringComparison.OrdinalIgnoreCase
        )) || type.GetFields(PublicMembers).Any(field => field.FieldType == parameter.ParameterType && field.Name.Equals(
            parameter.Name,
            StringComparison.OrdinalIgnoreCase
        ));
    }

    /// <summary>
    /// True when the constructor is marked [JsonConstructor].
    /// </summary>
    /// <param name="constructor">A public constructor of a data type.</param>
    private static bool IsJsonConstructor(ConstructorInfo constructor)
    {
        return constructor.GetCustomAttribute<JsonConstructorAttribute>() != null;
    }

    /// <summary>
    /// True when the constructor takes at least one parameter.
    /// </summary>
    /// <param name="constructor">A public constructor of a data type.</param>
    private static bool HasParameters(ConstructorInfo constructor)
    {
        return constructor.GetParameters().Length > 0;
    }

    /// <summary>
    /// The reasons the type can't be saved, each starting with the path to the member.
    /// </summary>
    public List<string> Errors { get; } = new();

    /// <summary>
    /// Members that would not be read back, one message each, starting with the path to the member.
    /// </summary>
    public List<string> Warnings { get; } = new();

    /// <summary>
    /// Checks a type and everything it contains, and adds to <see cref="Errors"/> and <see cref="Warnings"/>.
    /// </summary>
    /// <param name="type">The type to check.</param>
    /// <param name="path">The path to the type, such as "FarmData.Plots[].Owner", for the messages.</param>
    public void Visit(
        Type type,
        string path
    )
    {
        if (type.IsByRef || type.IsByRefLike || type.IsPointer)
        {
            Errors.Add($"{path}: {TypeNames.Display(type)} is a pointer; pointers can't be saved.");
            return;
        }

        Type underlying = Nullable.GetUnderlyingType(type);
        if (underlying != null)
        {
            Visit(
                underlying,
                path
            );
            return;
        }

        if (!_visited.Add(type) || type.IsEnum || Leaves.Contains(type) || typeof(JsonNode).IsAssignableFrom(type))
        {
            return;
        }

        if (!CheckAllowed(
            type,
            path
        ) || UnityValueConverterFactory.IsSupported(type))
        {
            return;
        }

        if (type.IsArray)
        {
            if (type.GetArrayRank() > 1)
            {
                Errors.Add($"{path}: multi-dimensional arrays aren't supported; use a jagged array (T[][]) or a List.");
                return;
            }

            Visit(
                type.GetElementType(),
                path + "[]"
            );
            return;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
        {
            Type[] pair = type.GetGenericArguments();
            Visit(
                pair[0],
                path + ".Key"
            );
            Visit(
                pair[1],
                path + ".Value"
            );
            return;
        }

        if (CollectionTypes.TryGetDictionaryTypes(
            type,
            out Type key,
            out Type value
        ))
        {
            CheckCollection(
                type,
                path
            );
            if (!key.IsEnum && !KeyTypes.Contains(key))
            {
                Errors.Add($"{path}: dictionary keys of type {TypeNames.Display(key)} aren't supported; use string, an integer type, an enum, or Guid.");
            }

            Visit(
                value,
                path + "[]"
            );
            return;
        }

        if (CollectionTypes.TryGetElementType(
            type,
            out Type element
        ))
        {
            CheckCollection(
                type,
                path
            );
            Visit(
                element,
                path + "[]"
            );
            return;
        }

        if (type.IsInterface)
        {
            if (!DataInterfaceShape.IsDataInterface(type))
            {
                Errors.Add($"{path}: {TypeNames.Display(type)} can't be created when loading; use a concrete class or a properties-only interface.");
                return;
            }

            VisitProperties(
                DataInterfaceShape.For(type),
                path
            );
            return;
        }

        if (type.IsAbstract)
        {
            Errors.Add($"{path}: {TypeNames.Display(type)} can't be created when loading; use a concrete class or a properties-only interface.");
            return;
        }

        if (IsFromNet(type) && !typeof(ITuple).IsAssignableFrom(type) && type.GetFields(PublicMembers).Length == 0)
        {
            Errors.Add($"{path}: {TypeNames.Display(type)} loses its value when it is saved; store the value as a number, a string, or a type of your own.");
            return;
        }

        VisitMembers(
            type,
            path,
            ConstructorParameters(
                type,
                path
            )
        );
    }

    /// <summary>
    /// Adds an error when a collection would not come back at load, and a warning for each member of its own.
    /// </summary>
    /// <param name="type">A collection type, but no array.</param>
    /// <param name="path">The path to the type, for the messages.</param>
    private void CheckCollection(
        Type type,
        string path
    )
    {
        string problem = CollectionTypes.ProblemWith(type);
        if (problem != null)
        {
            Errors.Add($"{path}: {TypeNames.Display(type)} {problem}");
            return;
        }

        foreach (MemberInfo member in type.GetMembers(PublicMembers))
        {
            bool isData = member is FieldInfo || (member is PropertyInfo property && HasOwnField(property));
            if (isData && !IsFromNet(member.DeclaringType) && !IsIgnored(member))
            {
                Warnings.Add($"{path}.{member.Name}: won't be stored, because {TypeNames.Display(type)} is stored as a collection; put the collection in a property of a class instead.");
            }
        }
    }

    /// <summary>
    /// Checks the types and names of all properties of a data interface.
    /// </summary>
    /// <param name="shape">The data interface.</param>
    /// <param name="path">The path to the interface; the property names are added to it.</param>
    private void VisitProperties(
        DataInterfaceShape shape,
        string path
    )
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (DataInterfaceProperty property in shape.Properties)
        {
            string propertyPath = path + "." + property.Name;
            if (property.HasOwnCode)
            {
                Errors.Add($"{propertyPath}: code in a data interface never runs; use an extension method, or a class instead of the interface.");
                continue;
            }

            if (property.Ignored)
            {
                continue;
            }

            CheckName(
                names,
                property.JsonName,
                property.Name,
                propertyPath
            );
            Visit(
                property.Type,
                propertyPath
            );
        }
    }

    /// <summary>
    /// Adds an error when two members would be stored under the same name.
    /// </summary>
    /// <param name="names">The members seen so far by their name in JSON, ignoring case; this one is added.</param>
    /// <param name="jsonName">The name in JSON.</param>
    /// <param name="name">The name in the mod's code.</param>
    /// <param name="path">The path to the member, for the message.</param>
    private void CheckName(
        Dictionary<string, string> names,
        string jsonName,
        string name,
        string path
    )
    {
        // A member that hides one of the base class has the same name in code, and simply replaces it.
        if (!names.TryAdd(
            jsonName,
            name
        ) && names[jsonName] != name)
        {
            Errors.Add($"{path}: is stored under the same name as {names[jsonName]}, because upper and lower case count as the same; rename one of them.");
        }
    }

    /// <summary>
    /// Adds an error and returns false for types that can never be stored, such as game objects, delegates, and tasks.
    /// </summary>
    /// <param name="type">The type to check.</param>
    /// <param name="path">The path to the type, for the message.</param>
    private bool CheckAllowed(
        Type type,
        string path
    )
    {
        string fullName = type.FullName ?? type.Name;
        string space = type.Namespace ?? string.Empty;
        string problem = null;
        if (IsGameObject(type))
        {
            problem = $"{fullName} is a game object; store its id or name instead.";
        }
        else if (space.StartsWith(
            "Il2Cpp",
            StringComparison.Ordinal
        ))
        {
            problem = $"{fullName} is an IL2CPP interop type; copy what you need into plain .NET types.";
        }
        else if (type == typeof(JsonElement))
        {
            problem = "JsonElement can't be saved until it is set; use JsonNode.";
        }
        else if (typeof(Delegate).IsAssignableFrom(type))
        {
            problem = $"{TypeNames.Display(type)} is a delegate; code can't be saved.";
        }
        else if (type == typeof(IntPtr) || type == typeof(UIntPtr))
        {
            problem = $"{TypeNames.Display(type)} is a pointer; pointers can't be saved.";
        }
        else if (typeof(MemberInfo).IsAssignableFrom(type))
        {
            problem = $"{TypeNames.Display(type)} is reflection metadata; store a name instead.";
        }
        else if (typeof(Task).IsAssignableFrom(type) || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>)) || type == typeof(ValueTask))
        {
            problem = $"{TypeNames.Display(type)} is a task; store its result instead.";
        }
        else if (fullName == "System.DateOnly" || fullName == "System.TimeOnly")
        {
            problem = $"{TypeNames.Display(type)} isn't supported by the game's .NET 6; use DateTime or a string.";
        }
        else if ((space == "UnityEngine" || space.StartsWith(
            "UnityEngine.",
            StringComparison.Ordinal
        )) && !UnityValueConverterFactory.IsSupported(type))
        {
            problem = $"{fullName} isn't supported; copy its values into your own fields.";
        }

        if (problem == null)
        {
            return true;
        }

        Errors.Add($"{path}: {problem}");
        return false;
    }

    /// <summary>
    /// Returns the parameter names of the constructor used at load, and adds an error when a class has none that can be
    /// used, or when one of its parameters belongs to no member.
    /// </summary>
    /// <param name="type">A class or struct.</param>
    /// <param name="path">The path to the type, for the message.</param>
    private HashSet<string> ConstructorParameters(
        Type type,
        string path
    )
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ConstructorInfo[] constructors = type.GetConstructors();
        ConstructorInfo chosen = constructors.FirstOrDefault(IsJsonConstructor);
        if (chosen == null && !type.IsValueType && constructors.All(HasParameters))
        {
            if (constructors.Length == 1)
            {
                chosen = constructors[0];
            }
            else
            {
                Errors.Add($"{path}: {TypeNames.Display(type)} needs a public parameterless constructor, exactly one public constructor, or one marked [JsonConstructor].");
            }
        }

        if (chosen != null)
        {
            foreach (ParameterInfo parameter in chosen.GetParameters())
            {
                names.Add(parameter.Name);
                if (!HasMemberFor(
                    type,
                    parameter
                ))
                {
                    Errors.Add($"{path}: the constructor parameter {parameter.Name} of {TypeNames.Display(type)} needs a public property or field with the same name and the type {TypeNames.Display(parameter.ParameterType)}.");
                }
            }
        }

        return names;
    }

    /// <summary>
    /// Checks the types of all public properties and fields, and warns about those that would not be read back.
    /// </summary>
    /// <param name="type">A class or struct.</param>
    /// <param name="path">The path to the type; the member names are added to it.</param>
    /// <param name="constructorParameters">Names of the members that the constructor fills in.</param>
    private void VisitMembers(
        Type type,
        string path,
        HashSet<string> constructorParameters
    )
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (PropertyInfo property in type.GetProperties(PublicMembers))
        {
            if (property.GetIndexParameters().Length > 0 || IsIgnored(property))
            {
                continue;
            }

            string memberPath = path + "." + property.Name;
            CheckName(
                names,
                JsonNameOf(property),
                property.Name,
                memberPath
            );
            if (property.GetMethod?.IsPublic != true)
            {
                continue;
            }

            if (!constructorParameters.Contains(property.Name))
            {
                CheckSetter(
                    property,
                    memberPath
                );
            }

            Visit(
                property.PropertyType,
                memberPath
            );
        }

        foreach (FieldInfo field in type.GetFields(PublicMembers))
        {
            if (IsIgnored(field))
            {
                continue;
            }

            string memberPath = path + "." + field.Name;
            CheckName(
                names,
                JsonNameOf(field),
                field.Name,
                memberPath
            );
            if (field.IsInitOnly && !constructorParameters.Contains(field.Name))
            {
                Warnings.Add($"{memberPath}: readonly field won't be read back; remove readonly.");
            }

            Visit(
                field.FieldType,
                memberPath
            );
        }
    }

    /// <summary>
    /// Adds a warning when a property holds data of its own that nothing sets at load.
    /// </summary>
    /// <param name="property">A property with a public getter, which no constructor parameter belongs to.</param>
    /// <param name="path">The path to the property, for the message.</param>
    private void CheckSetter(
        PropertyInfo property,
        string path
    )
    {
        string type = TypeNames.Display(property.PropertyType);
        if (property.SetMethod == null)
        {
            if (IsReferenceData(property.PropertyType) || HasOwnField(property))
            {
                Warnings.Add($"{path}: get-only {type} won't be read back on .NET 6; add a setter.");
            }
        }
        else if (!property.SetMethod.IsPublic && !property.IsDefined(typeof(JsonIncludeAttribute)))
        {
            Warnings.Add($"{path}: {type} won't be read back because its setter isn't public; make it public or add [JsonInclude].");
        }
    }
}
