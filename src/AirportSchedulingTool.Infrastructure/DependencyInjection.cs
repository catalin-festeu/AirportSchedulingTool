using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AirportSchedulingTool.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("AirportDb") ?? 
                throw new InvalidOperationException("Connection string 'AirportDb' is missing");

            services.AddDbContext<AirportDbContext>(options =>
            {
                options.UseNpgsql(connectionString);
            });

            services.AddScoped<IAirlineRepository, AirlineRepository>();
            services.AddScoped<IAircraftRepository, AircraftRepository>();
            services.AddScoped<IFlightRepository, FlightRepository>();
            services.AddScoped<IScheduleRepository, ScheduleRepository>();
            services.AddScoped<IBookingRepository, BookingRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<ITransactionManager, TransactionManager>();

            return services;
        }
    }
}
