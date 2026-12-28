FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/Directory.Build.props backend/
COPY backend/PulseWatch.sln backend/
COPY backend/src/PulseWatch.Domain/PulseWatch.Domain.csproj backend/src/PulseWatch.Domain/
COPY backend/src/PulseWatch.Application/PulseWatch.Application.csproj backend/src/PulseWatch.Application/
COPY backend/src/PulseWatch.Infrastructure/PulseWatch.Infrastructure.csproj backend/src/PulseWatch.Infrastructure/
COPY backend/src/PulseWatch.ML/PulseWatch.ML.csproj backend/src/PulseWatch.ML/
COPY backend/src/PulseWatch.API/PulseWatch.API.csproj backend/src/PulseWatch.API/
COPY backend/src/PulseWatch.Worker/PulseWatch.Worker.csproj backend/src/PulseWatch.Worker/
COPY backend/tests/PulseWatch.UnitTests/PulseWatch.UnitTests.csproj backend/tests/PulseWatch.UnitTests/
COPY backend/tests/PulseWatch.IntegrationTests/PulseWatch.IntegrationTests.csproj backend/tests/PulseWatch.IntegrationTests/
COPY backend/tests/PulseWatch.ML.Tests/PulseWatch.ML.Tests.csproj backend/tests/PulseWatch.ML.Tests/

RUN dotnet restore backend/src/PulseWatch.API/PulseWatch.API.csproj

COPY backend/ backend/
RUN dotnet publish backend/src/PulseWatch.API/PulseWatch.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ModelStorage__RootPath=/data/models
EXPOSE 8080
ENTRYPOINT ["dotnet", "PulseWatch.API.dll"]
