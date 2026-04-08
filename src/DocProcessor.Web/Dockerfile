FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

# Create non-root user
RUN adduser --disabled-password --gecos "" appuser \
    && chown -R appuser:appuser /app

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files first for better layer caching
COPY DocProcessing.sln Directory.Build.props Directory.Packages.props ./
COPY src/DocProcessor.Shared/DocProcessor.Shared.csproj src/DocProcessor.Shared/
COPY src/DocProcessor.Api/DocProcessor.Api.csproj src/DocProcessor.Api/
COPY src/DocProcessor.Web/DocProcessor.Web.csproj src/DocProcessor.Web/
RUN dotnet restore src/DocProcessor.Web/DocProcessor.Web.csproj

# Copy source and publish
COPY src/ src/
RUN dotnet publish src/DocProcessor.Web/DocProcessor.Web.csproj -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

USER appuser
ENTRYPOINT ["dotnet", "DocProcessor.Web.dll"]
