FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, so this layer is cached until a project file changes
COPY Directory.Build.props ./
COPY src/ExpenseTracker.Core/ExpenseTracker.Core.csproj src/ExpenseTracker.Core/
COPY src/ExpenseTracker.Data/ExpenseTracker.Data.csproj src/ExpenseTracker.Data/
COPY src/ExpenseTracker.Api/ExpenseTracker.Api.csproj src/ExpenseTracker.Api/
RUN dotnet restore src/ExpenseTracker.Api/ExpenseTracker.Api.csproj

COPY src/ src/
RUN dotnet publish src/ExpenseTracker.Api/ExpenseTracker.Api.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Chiseled = no shell, no package manager, non-root user built in
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ExpenseTracker.Api.dll"]