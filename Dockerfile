# Multi-stage Dockerfile for Vehicle Fleet Management Microservice
# Build stage: restore and compile the solution
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution-level files for restore
COPY Directory.Build.props ./
COPY Directory.Build.targets ./
COPY NuGet.config ./
COPY global.json ./
COPY .editorconfig ./

# Copy project files for restore
COPY src/GtMotive.Estimate.Microservice.Host/GtMotive.Estimate.Microservice.Host.csproj src/GtMotive.Estimate.Microservice.Host/
COPY src/GtMotive.Estimate.Microservice.Api/GtMotive.Estimate.Microservice.Api.csproj src/GtMotive.Estimate.Microservice.Api/
COPY src/GtMotive.Estimate.Microservice.ApplicationCore/GtMotive.Estimate.Microservice.ApplicationCore.csproj src/GtMotive.Estimate.Microservice.ApplicationCore/
COPY src/GtMotive.Estimate.Microservice.Infrastructure/GtMotive.Estimate.Microservice.Infrastructure.csproj src/GtMotive.Estimate.Microservice.Infrastructure/
COPY src/GtMotive.Estimate.Microservice.Domain/GtMotive.Estimate.Microservice.Domain.csproj src/GtMotive.Estimate.Microservice.Domain/

# Restore dependencies
RUN dotnet restore src/GtMotive.Estimate.Microservice.Host/GtMotive.Estimate.Microservice.Host.csproj

# Copy all source code
COPY src/ src/

# Build the application
RUN dotnet build src/GtMotive.Estimate.Microservice.Host/GtMotive.Estimate.Microservice.Host.csproj -c Release --no-restore

# Publish stage
FROM build AS publish
RUN dotnet publish src/GtMotive.Estimate.Microservice.Host/GtMotive.Estimate.Microservice.Host.csproj -c Release -o /app/publish --no-build

# Runtime stage: lightweight image for execution
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Configure the application port (default 8080)
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "GtMotive.Estimate.Microservice.Host.dll"]
