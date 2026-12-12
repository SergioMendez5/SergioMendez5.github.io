FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/PortfolioApi.csproj backend/
RUN dotnet restore backend/PortfolioApi.csproj
COPY backend/ backend/
RUN dotnet publish backend/PortfolioApi.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PortfolioApi.dll"]
