# Сборка
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY SneakersShopWeb.csproj ./
RUN dotnet restore

COPY . ./
RUN dotnet publish SneakersShopWeb.csproj -c Release -o /app/publish /p:UseAppHost=false

# Запуск
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_NOLOGO=1 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1

COPY --from=build /app/publish ./

EXPOSE 8080
ENTRYPOINT ["dotnet", "SneakersShopWeb.dll"]
