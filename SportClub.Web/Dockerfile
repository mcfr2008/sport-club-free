# Built from the repository root (docker compose sets the context), like the API.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY SportClub.Web/SportClub.Web.csproj SportClub.Web/
RUN dotnet restore SportClub.Web/SportClub.Web.csproj
COPY SportClub.Web/ SportClub.Web/
RUN dotnet publish SportClub.Web/SportClub.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SportClub.Web.dll"]
