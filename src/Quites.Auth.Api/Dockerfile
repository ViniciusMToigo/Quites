# Builds the Quites.Auth.Api image. Build context: the repository root.
#   docker build -f src/Quites.Auth.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /repo

# Restore first, in its own layer, so code changes don't re-download packages.
COPY global.json Directory.Build.props ./
COPY src/Quites.Domain/Quites.Domain.csproj src/Quites.Domain/
COPY src/Quites.Application/Quites.Application.csproj src/Quites.Application/
COPY src/Quites.Infrastructure/Quites.Infrastructure.csproj src/Quites.Infrastructure/
COPY src/Quites.Web.Common/Quites.Web.Common.csproj src/Quites.Web.Common/
COPY src/Quites.Auth.Api/Quites.Auth.Api.csproj src/Quites.Auth.Api/
RUN dotnet restore src/Quites.Auth.Api/Quites.Auth.Api.csproj

COPY src/ src/
RUN dotnet publish src/Quites.Auth.Api/Quites.Auth.Api.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .

# HTTP only: the hosting platform terminates HTTPS in front of the container.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Quites.Auth.Api.dll"]
