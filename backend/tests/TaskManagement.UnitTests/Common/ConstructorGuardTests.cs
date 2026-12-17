using System.Reflection;
using System.Runtime.CompilerServices;
using FluentAssertions;
using Moq;
using TaskManagement.Api.Controllers;
using TaskManagement.Api.Middleware;
using TaskManagement.Application.Services;
using TaskManagement.Infrastructure.Identity;

namespace TaskManagement.UnitTests.Common;

public class ConstructorGuardTests
{
    private static readonly Type[] GuardedTypes =
    [
        typeof(AuthController),
        typeof(UsersController),
        typeof(GlobalExceptionHandler),
        typeof(AuthService),
        typeof(UserService),
        typeof(IdentityService),
        typeof(IdentitySeeder),
        typeof(JwtTokenService),
    ];

    public static TheoryData<Type, string> Dependencies
    {
        get
        {
            var data = new TheoryData<Type, string>();
            foreach (var type in GuardedTypes)
            {
                foreach (var parameter in GetConstructor(type).GetParameters())
                {
                    data.Add(type, parameter.Name ?? string.Empty);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Dependencies))]
    public void Constructor_NullDependency_ThrowsArgumentNullExceptionForThatParameter(Type type, string parameterName)
    {
        var constructor = GetConstructor(type);
        var arguments = constructor.GetParameters()
            .Select(p => p.Name == parameterName ? null : CreateStub(p.ParameterType))
            .ToArray();

        var act = () => constructor.Invoke(BindingFlags.DoNotWrapExceptions, binder: null, arguments, culture: null);

        act.Should().Throw<ArgumentNullException>().WithParameterName(parameterName);
    }

    private static ConstructorInfo GetConstructor(Type type) => type.GetConstructors().Single();

    // The guards run before any dependency is used, so classes do not need to be functional.
    private static object CreateStub(Type type)
    {
        if (type == typeof(TimeProvider))
        {
            return TimeProvider.System;
        }

        return type.IsInterface
            ? ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object
            : RuntimeHelpers.GetUninitializedObject(type);
    }
}
