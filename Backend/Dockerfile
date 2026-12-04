# API de Caja ISP (.NET 10). Contexto de build: carpeta Backend/
#   docker build -t cajaisp-api ./Backend

# ---- build ----------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero solo los .csproj: la restauración queda en caché mientras no cambien las dependencias.
COPY src/CajaIsp.Domain/CajaIsp.Domain.csproj src/CajaIsp.Domain/
COPY src/CajaIsp.Application/CajaIsp.Application.csproj src/CajaIsp.Application/
COPY src/CajaIsp.Infrastructure/CajaIsp.Infrastructure.csproj src/CajaIsp.Infrastructure/
COPY src/CajaIsp.Api/CajaIsp.Api.csproj src/CajaIsp.Api/
RUN dotnet restore src/CajaIsp.Api/CajaIsp.Api.csproj

# Código + scripts SQL (Infrastructure los embebe desde Database/ para la migración).
COPY src/ src/
COPY Database/ Database/
RUN dotnet publish src/CajaIsp.Api/CajaIsp.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- runtime --------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# La imagen corre como el usuario sin privilegios "app"; logs/ debe existir y ser suyo (Serilog escribe ahí).
RUN mkdir -p /app/logs && chown app:app /app/logs

COPY --from=build --chown=app:app /app/publish .

USER app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080

ENTRYPOINT ["dotnet", "CajaIsp.Api.dll"]
