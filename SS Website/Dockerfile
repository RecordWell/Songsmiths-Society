# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy all project files into container
COPY . .

# Restore and Publish
RUN dotnet restore "SS Website.csproj"
RUN dotnet publish "SS Website.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Stage 2: Final Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Copy published binaries
COPY --from=build /app/publish .

# Grant full read/write permissions to /app so SQLite can create app.db
USER root
RUN chmod -R 777 /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "SS Website.dll"]