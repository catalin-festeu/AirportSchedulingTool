FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY ["src/AirportSchedulingTool.Api/AirportSchedulingTool.Api.csproj", "src/AirportSchedulingTool.Api/"]
COPY ["src/AirportSchedulingTool.Application/AirportSchedulingTool.Application.csproj", "src/AirportSchedulingTool.Application/"]
COPY ["src/AirportSchedulingTool.Domain/AirportSchedulingTool.Domain.csproj", "src/AirportSchedulingTool.Domain/"]
COPY ["src/AirportSchedulingTool.Infrastructure/AirportSchedulingTool.Infrastructure.csproj", "src/AirportSchedulingTool.Infrastructure/"]

RUN dotnet restore src/AirportSchedulingTool.Api/AirportSchedulingTool.Api.csproj

COPY src/ src/
RUN dotnet publish src/AirportSchedulingTool.Api/AirportSchedulingTool.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore
RUN mkdir /logs

FROM build AS migrations
RUN dotnet tool install dotnet-ef --tool-path /tools --version 10.0.15
RUN ConnectionStrings__AirportDb="Host=localhost;Database=airport" \
    /tools/dotnet-ef migrations script --idempotent --no-build \
    --project src/AirportSchedulingTool.Infrastructure \
    --startup-project src/AirportSchedulingTool.Api \
    --configuration Release \
    --output /app/migrations.sql

FROM postgres:18 AS db-init
COPY --from=migrations /app/migrations.sql /db-init/migrations.sql
COPY seed.sql /db-init/seed.sql
COPY docker/db-init.sh /db-init/run.sh
ENTRYPOINT ["/bin/sh", "/db-init/run.sh"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS final
WORKDIR /app

COPY --from=build /app/publish .
COPY --from=build --chown=app:app /logs/ /logs/

ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID
EXPOSE 8080

ENTRYPOINT ["dotnet", "AirportSchedulingTool.Api.dll"]
