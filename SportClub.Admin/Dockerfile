# Built from the repository root (docker compose sets the context), like the API.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY SportClub.Admin/SportClub.Admin.csproj SportClub.Admin/
RUN dotnet restore SportClub.Admin/SportClub.Admin.csproj
COPY SportClub.Admin/ SportClub.Admin/
RUN dotnet publish SportClub.Admin/SportClub.Admin.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SportClub.Admin.dll"]
