using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.Services;
using OrderManagement.Application.Validators;

namespace OrderManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IWorkOrderService, WorkOrderService>();
        services.AddScoped<ITechnicianService, TechnicianService>();

        services.AddScoped<IValidator<CreateWorkOrderRequest>, CreateWorkOrderRequestValidator>();
        services.AddScoped<IValidator<UpdateWorkOrderRequest>, UpdateWorkOrderRequestValidator>();
        services.AddScoped<IValidator<CreateTechnicianRequest>, CreateTechnicianRequestValidator>();
        services.AddScoped<IValidator<UpdateTechnicianRequest>, UpdateTechnicianRequestValidator>();

        return services;
    }
}
