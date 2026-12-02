FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore TRadeTurk.slnx
RUN dotnet publish src/TRadeTurk.WebAPI/TRadeTurk.WebAPI.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
EXPOSE 8080
# Run as the non-root user that ships with the official .NET images.
USER $APP_UID
ENTRYPOINT ["dotnet", "TRadeTurk.WebAPI.dll"]
