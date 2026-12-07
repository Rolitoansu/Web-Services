# Compilar desde la raíz del repositorio:  docker build -f src/Carburo.Collector/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1) Restaurar solo con los .csproj para aprovechar la caché de capas de Docker
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Carburo.Shared/Carburo.Shared.csproj src/Carburo.Shared/
COPY src/Carburo.Contracts/Carburo.Contracts.csproj src/Carburo.Contracts/
COPY src/Carburo.Collector/Carburo.Collector.csproj src/Carburo.Collector/
RUN dotnet restore src/Carburo.Collector/Carburo.Collector.csproj

# 2) Copiar el código y publicar
COPY src/ src/
RUN dotnet publish src/Carburo.Collector/Carburo.Collector.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Carburo.Collector.dll"]
