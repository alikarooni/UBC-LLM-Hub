# Use the official .NET 9.0 runtime as base image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5000
EXPOSE 5001

# Use the official .NET 9.0 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy the project file and restore dependencies
COPY ["UBC LLM Hub/UBC LLM Hub.csproj", "UBC LLM Hub/"]
RUN dotnet restore "UBC LLM Hub/UBC LLM Hub.csproj"

# Copy the rest of the source code
COPY . .
WORKDIR "/src/UBC LLM Hub"

# Build the application
RUN dotnet build "UBC LLM Hub.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "UBC LLM Hub.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Create the final runtime image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Set environment variables for production
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:5000

# Create a non-root user for security
RUN adduser --disabled-password --gecos '' appuser && chown -R appuser /app
USER appuser

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:5000/api/health || exit 1

ENTRYPOINT ["dotnet", "UBC LLM Hub.dll"]
