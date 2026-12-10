# Builds the Racha.Auth.Api image. Build context: the repository root.
#   docker build -f src/Racha.Auth.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /repo

# Restore first, in its own layer, so code changes don't re-download packages.
COPY global.json Directory.Build.props ./
COPY src/Racha.Domain/Racha.Domain.csproj src/Racha.Domain/
COPY src/Racha.Application/Racha.Application.csproj src/Racha.Application/
COPY src/Racha.Infrastructure/Racha.Infrastructure.csproj src/Racha.Infrastructure/
COPY src/Racha.Web.Common/Racha.Web.Common.csproj src/Racha.Web.Common/
COPY src/Racha.Auth.Api/Racha.Auth.Api.csproj src/Racha.Auth.Api/
RUN dotnet restore src/Racha.Auth.Api/Racha.Auth.Api.csproj

COPY src/ src/
RUN dotnet publish src/Racha.Auth.Api/Racha.Auth.Api.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .

# HTTP only: the hosting platform terminates HTTPS in front of the container.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Racha.Auth.Api.dll"]
