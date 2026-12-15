FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "."]
COPY ["frontend/AIBookReader.Front/AIBookReader.Front.csproj", "frontend/AIBookReader.Front/"]
RUN dotnet restore "frontend/AIBookReader.Front/AIBookReader.Front.csproj"

COPY . .
WORKDIR "/src/frontend/AIBookReader.Front"
RUN dotnet publish "AIBookReader.Front.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AIBookReader.Front.dll"]