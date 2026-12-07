# Compilar desde la raíz del repositorio:  docker build -f src/Carburo.Data.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1) Restaurar solo con los .csproj para aprovechar la caché de capas de Docker
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Carburo.Shared/Carburo.Shared.csproj src/Carburo.Shared/
COPY src/Carburo.Contracts/Carburo.Contracts.csproj src/Carburo.Contracts/
COPY src/Carburo.Data.Api/Carburo.Data.Api.csproj src/Carburo.Data.Api/
RUN dotnet restore src/Carburo.Data.Api/Carburo.Data.Api.csproj

# 2) Copiar el código y publicar
COPY src/ src/
RUN dotnet publish src/Carburo.Data.Api/Carburo.Data.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

EXPOSE 8080 8081
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Carburo.Data.Api.dll"]
