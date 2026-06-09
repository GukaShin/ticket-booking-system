# Build context is the repository root.
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore (copy project files first for layer caching)
COPY ["src/TicketSystem.Domain/TicketSystem.Domain.csproj", "src/TicketSystem.Domain/"]
COPY ["src/TicketSystem.Application/TicketSystem.Application.csproj", "src/TicketSystem.Application/"]
COPY ["src/TicketSystem.Infrastructure/TicketSystem.Infrastructure.csproj", "src/TicketSystem.Infrastructure/"]
COPY ["src/TicketSystem.ServiceDefaults/TicketSystem.ServiceDefaults.csproj", "src/TicketSystem.ServiceDefaults/"]
COPY ["src/TicketSystem.Api/TicketSystem.Api.csproj", "src/TicketSystem.Api/"]
RUN dotnet restore "src/TicketSystem.Api/TicketSystem.Api.csproj"

COPY src/ src/
RUN dotnet publish "src/TicketSystem.Api/TicketSystem.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "TicketSystem.Api.dll"]
