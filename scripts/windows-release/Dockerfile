FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY server/ ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "TravelAgencyManagementSystem.Api.dll"]
