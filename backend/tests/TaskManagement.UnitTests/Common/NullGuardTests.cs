using System.Reflection;
using System.Runtime.CompilerServices;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using TaskManagement.Application.Services;
using TaskManagement.Infrastructure.Identity;

namespace TaskManagement.UnitTests.Common;

/// <summary>
/// Finds every public constructor and method in the API, Application and Infrastructure projects and calls it
/// with null for one argument at a time. Each call must fail with an ArgumentNullException for that argument.
/// </summary>
public class NullGuardTests
{
    private static readonly Assembly[] Assemblies =
    [
        typeof(Program).Assembly,
        typeof(AuthService).Assembly,
        typeof(IdentityService).Assembly,
    ];

    [Fact]
    public async Task PublicMembers_RequiredArgumentIsNull_ThrowArgumentNullException()
    {
        var missingGuards = new List<string>();

        foreach (var type in Assemblies.SelectMany(a => a.GetTypes()).Where(IsCheckedType))
        {
            foreach (var member in GetPublicMembers(type))
            {
                foreach (var parameter in member.GetParameters().Where(IsRequiredReference))
                {
                    if (!await RejectsNullAsync(type, member, parameter))
                    {
                        missingGuards.Add($"{type.Name}.{member.Name}: {parameter.Name}");
                    }
                }
            }
        }

        // Joined into one text so that a failure lists every missing guard, not just the first.
        string.Join(Environment.NewLine, missingGuards).Should().BeEmpty();
    }

    // Skips DTOs (validators check their values), generated migrations and compiler-generated types.
    private static bool IsCheckedType(Type type) =>
        type is { IsClass: true, IsNestedPrivate: false, Namespace: not null }
        && type.Namespace.StartsWith("TaskManagement.", StringComparison.Ordinal)
        && !type.Namespace.Contains(".DTOs", StringComparison.Ordinal)
        && !type.Namespace.EndsWith(".Migrations", StringComparison.Ordinal);

    private static IEnumerable<MethodBase> GetPublicMembers(Type type)
    {
        const BindingFlags declaredHere =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        // Special names are property getters and setters.
        return type.GetConstructors().Concat<MethodBase>(type.GetMethods(declaredHere).Where(m => !m.IsSpecialName));
    }

    // True for "string name", false for "string? name" and for value types such as int.
    private static bool IsRequiredReference(ParameterInfo parameter) =>
        !parameter.ParameterType.IsValueType
        && new NullabilityInfoContext().Create(parameter).WriteState == NullabilityState.NotNull;

    private static async Task<bool> RejectsNullAsync(Type type, MethodBase member, ParameterInfo nullParameter)
    {
        var arguments = member.GetParameters()
            .Select(p => p == nullParameter ? null : CreateStub(p.ParameterType))
            .ToArray();

        try
        {
            var result = member is ConstructorInfo constructor
                ? constructor.Invoke(BindingFlags.DoNotWrapExceptions, null, arguments, null)
                : member.Invoke(
                    member.IsStatic ? null : CreateStub(type),
                    BindingFlags.DoNotWrapExceptions,
                    null,
                    arguments,
                    null);

            // An async method only reports its exception when it is awaited.
            switch (result)
            {
                case Task task:
                    await task;
                    break;
                case ValueTask<bool> valueTask:
                    await valueTask;
                    break;
            }

            return false;
        }
        catch (Exception exception)
        {
            return exception is ArgumentNullException nullException && nullException.ParamName == nullParameter.Name;
        }
    }

    // Guards run first, so the other arguments only have to be non-null; they do not have to work.
    private static object CreateStub(Type type)
    {
        if (type == typeof(string))
        {
            return string.Empty;
        }

        if (type == typeof(HttpContext))
        {
            return new DefaultHttpContext();
        }

        if (type == typeof(TimeProvider))
        {
            return TimeProvider.System;
        }

        if (type == typeof(Stream))
        {
            return Stream.Null;
        }

        return type.IsInterface
            ? ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object
            : RuntimeHelpers.GetUninitializedObject(type);
    }
}
