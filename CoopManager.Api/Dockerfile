# Multi-stage build targeting .NET 10 that restores both CoopManager.Api and CoopManager.Shared:

# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["CoopManager.Api/CoopManager.Api.csproj", "CoopManager.Api/"]
COPY ["CoopManager.Shared/CoopManager.Shared.csproj", "CoopManager.Shared/"]
RUN dotnet restore "CoopManager.Api/CoopManager.Api.csproj"

COPY . .
WORKDIR "/src/CoopManager.Api"
RUN dotnet publish "CoopManager.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 10000

USER app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CoopManager.Api.dll"]