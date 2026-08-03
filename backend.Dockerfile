FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy project files for restore
COPY src/ETOP.API/ETOP.API.csproj src/ETOP.API/
COPY src/ETOP.Application/ETOP.Application.csproj src/ETOP.Application/
COPY src/ETOP.Domain/ETOP.Domain.csproj src/ETOP.Domain/
COPY src/ETOP.Infrastructure/ETOP.Infrastructure.csproj src/ETOP.Infrastructure/
COPY src/ETOP.IsatPhoneAdapter/ETOP.IsatPhoneAdapter.csproj src/ETOP.IsatPhoneAdapter/
COPY src/ETOP.AdapterSDK/ETOP.AdapterSDK.csproj src/ETOP.AdapterSDK/
COPY src/ETOP.RealTime/ETOP.RealTime.csproj src/ETOP.RealTime/
COPY src/ETOP.MockAdapter/ETOP.MockAdapter.csproj src/ETOP.MockAdapter/
COPY src/ETOP.Alerting/ETOP.Alerting.csproj src/ETOP.Alerting/

# Restore dependencies
RUN dotnet restore src/ETOP.API/ETOP.API.csproj

# Copy the remaining source code
COPY src/ src/

# Publish the application
RUN dotnet publish src/ETOP.API/ETOP.API.csproj -c Release -o /app/publish /p:UseAppHost=false

# Final stage/image
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .

# Set environment variables for production
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:5000

# We run as root in the container by default (required if accessing /dev/ttyUSB0 without complex permissions)
# Expose the API port
EXPOSE 5000

# Start the API
ENTRYPOINT ["dotnet", "ETOP.API.dll"]
