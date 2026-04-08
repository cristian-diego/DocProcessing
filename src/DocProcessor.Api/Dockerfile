FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

# Install curl for health checks and create non-root user
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && adduser --disabled-password --gecos "" appuser \
    && mkdir -p /data /uploads /testdata \
    && chown -R appuser:appuser /data /uploads /testdata /app

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files first for better layer caching
COPY DocProcessing.sln Directory.Build.props Directory.Packages.props ./
COPY src/DocProcessor.Shared/DocProcessor.Shared.csproj src/DocProcessor.Shared/
COPY src/DocProcessor.Api/DocProcessor.Api.csproj src/DocProcessor.Api/
COPY src/DocProcessor.Web/DocProcessor.Web.csproj src/DocProcessor.Web/
RUN dotnet restore src/DocProcessor.Api/DocProcessor.Api.csproj

# Copy source and publish
COPY src/ src/
RUN dotnet publish src/DocProcessor.Api/DocProcessor.Api.csproj -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

USER appuser
ENTRYPOINT ["dotnet", "DocProcessor.Api.dll"]
