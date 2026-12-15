FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "."]
COPY ["src/AIBookReader.Domain/AIBookReader.Domain.csproj", "src/AIBookReader.Domain/"]
COPY ["src/AIBookReader.Contracts/AIBookReader.Contracts.csproj", "src/AIBookReader.Contracts/"]
COPY ["src/AIBookReader.Application/AIBookReader.Application.csproj", "src/AIBookReader.Application/"]
COPY ["src/AIBookReader.Infrastructure/AIBookReader.Infrastructure.csproj", "src/AIBookReader.Infrastructure/"]
COPY ["src/AIBookReader.ServiceDefaults/AIBookReader.ServiceDefaults.csproj", "src/AIBookReader.ServiceDefaults/"]
COPY ["src/AIBookReader.Api/AIBookReader.Api.csproj", "src/AIBookReader.Api/"]
RUN dotnet restore "src/AIBookReader.Api/AIBookReader.Api.csproj"

COPY . .
WORKDIR "/src/src/AIBookReader.Api"
RUN dotnet publish "AIBookReader.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AIBookReader.Api.dll"]