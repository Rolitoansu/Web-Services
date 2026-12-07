FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["MIW.WS.TrabajoFinal.Logging.csproj", "."]
RUN dotnet restore "./MIW.WS.TrabajoFinal.Logging.csproj"
COPY . .
WORKDIR "/src/."
RUN dotnet build "./MIW.WS.TrabajoFinal.Logging.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./MIW.WS.TrabajoFinal.Logging.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS="https://+:443;http://+:80"
# La contraseña del certificado llega en tiempo de ejecución: ASPNETCORE_Kestrel__Certificates__Default__Password
ENV ASPNETCORE_Kestrel__Certificates__Default__Path="certificate.pfx"
ENTRYPOINT ["dotnet", "MIW.WS.TrabajoFinal.Logging.dll"]
