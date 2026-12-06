FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/EvCharging.Api/EvCharging.Api.csproj src/EvCharging.Api/
RUN dotnet restore src/EvCharging.Api/EvCharging.Api.csproj

COPY src/EvCharging.Api/ src/EvCharging.Api/
RUN dotnet publish src/EvCharging.Api/EvCharging.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Debian-based aspnet image includes tzdata required for Europe/London UK calendar calculations.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish ./

USER $APP_UID
EXPOSE 8080

# Supports both fixed port 8080 (Docker/Fly.io) and dynamic $PORT injected by platforms like Render.
ENTRYPOINT ["sh", "-c", "exec dotnet EvCharging.Api.dll --urls http://0.0.0.0:${PORT:-8080}"]

