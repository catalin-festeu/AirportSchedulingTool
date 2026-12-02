using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Queries;
using AirportSchedulingTool.Application.Services;
using AirportSchedulingTool.Application.Validators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace AirportSchedulingTool.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<AirlineService>();
            services.AddScoped<AircraftService>();
            services.AddScoped<FlightService>();
            services.AddScoped<IValidator<CreateAirlineCommand>, CreateAirlineCommandValidator>();
            services.AddScoped<IValidator<CreateAircraftCommand>, CreateAircraftCommandValidator>();
            services.AddScoped<IValidator<CreateFlightCommand>, CreateFlightCommandValidator>();
            services.AddScoped<IValidator<ListAircraftQuery>, ListAircraftQueryValidator>();

            return services;
        }
    }
}
