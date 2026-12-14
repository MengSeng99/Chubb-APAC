# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["backend/Claims.API/Claims.API.csproj", "backend/Claims.API/"]
COPY ["backend/Claims.Application/Claims.Application.csproj", "backend/Claims.Application/"]
COPY ["backend/Claims.Domain/Claims.Domain.csproj", "backend/Claims.Domain/"]
COPY ["backend/Claims.Infrastructure/Claims.Infrastructure.csproj", "backend/Claims.Infrastructure/"]

RUN dotnet restore "backend/Claims.API/Claims.API.csproj"

COPY . .
RUN dotnet publish "backend/Claims.API/Claims.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Claims.API.dll"]
