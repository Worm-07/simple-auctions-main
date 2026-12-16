# Steg 1, bygg appen med hela .NET SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY SimpleAuctions.csproj .
RUN dotnet restore SimpleAuctions.csproj
COPY . .
RUN dotnet publish SimpleAuctions.csproj --configuration Release --no-restore --output /app

# Steg 2, kör appen i en mindre image som bara innehåller det som behövs för att köra
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "SimpleAuctions.dll"]
