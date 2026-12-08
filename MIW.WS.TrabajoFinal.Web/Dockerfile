FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM node:22-alpine AS frontend
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["MIW.WS.TrabajoFinal.Web.csproj", "."]
RUN dotnet restore "./MIW.WS.TrabajoFinal.Web.csproj"
COPY . .
RUN dotnet publish "./MIW.WS.TrabajoFinal.Web.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
COPY --from=frontend /app/dist ./wwwroot
ENV ASPNETCORE_URLS="https://+:443;http://+:80"
ENTRYPOINT ["dotnet", "MIW.WS.TrabajoFinal.Web.dll"]
