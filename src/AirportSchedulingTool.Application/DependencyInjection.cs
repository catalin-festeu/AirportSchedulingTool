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
            services.AddScoped<ScheduleService>();
            services.AddScoped<IValidator<CreateAirlineCommand>, CreateAirlineCommandValidator>();
            services.AddScoped<IValidator<CreateAircraftCommand>, CreateAircraftCommandValidator>();
            services.AddScoped<IValidator<CreateFlightCommand>, CreateFlightCommandValidator>();
            services.AddScoped<IValidator<CreateScheduleCommand>, CreateScheduleCommandValidator>();
            services.AddScoped<IValidator<ListAircraftQuery>, ListAircraftQueryValidator>();
            services.AddScoped<IValidator<SearchSchedulesQuery>, SearchSchedulesQueryValidator>();

            return services;
        }
    }
}
