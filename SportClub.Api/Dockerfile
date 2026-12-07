# Built from the repository root (docker compose sets the context), because the API needs
# SportClub.Domain and SportClub.Infrastructure beside it.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files first: the restore layer is reused until a dependency changes.
COPY SportClub.Domain/SportClub.Domain.csproj SportClub.Domain/
COPY SportClub.Infrastructure/SportClub.Infrastructure.csproj SportClub.Infrastructure/
COPY SportClub.Api/SportClub.Api.csproj SportClub.Api/
RUN dotnet restore SportClub.Api/SportClub.Api.csproj

COPY SportClub.Domain/ SportClub.Domain/
COPY SportClub.Infrastructure/ SportClub.Infrastructure/
COPY SportClub.Api/ SportClub.Api/
RUN dotnet publish SportClub.Api/SportClub.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
# Uploaded files (Uploads__Path): a named volume mounted here starts with this folder's owner.
RUN mkdir -p /data/uploads && chown $APP_UID /data/uploads
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SportClub.Api.dll"]
