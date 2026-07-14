using ERPInventory.Application.Abstraction.Behaviors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace ERPInventory.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationValidation(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        foreach (var validatorType in assembly.GetTypes().Where(x => x is { IsAbstract: false, IsInterface: false }))
        {
            foreach (var validatorInterface in validatorType.GetInterfaces()
                         .Where(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IValidator<>)))
            {
                services.AddTransient(validatorInterface, validatorType);
            }
        }

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
