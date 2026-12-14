FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY src/ ./src/
RUN dotnet publish src/TravelAgencyManagementSystem.Api -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /publish/ ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "TravelAgencyManagementSystem.Api.dll"]
