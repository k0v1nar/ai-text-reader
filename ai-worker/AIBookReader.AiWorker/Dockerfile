# Stage 1: build .NET
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "."]
COPY ["src/AIBookReader.Contracts/AIBookReader.Contracts.csproj", "src/AIBookReader.Contracts/"]
COPY ["ai-worker/AIBookReader.AiWorker/AIBookReader.AiWorker.csproj", "ai-worker/AIBookReader.AiWorker/"]
RUN dotnet restore "ai-worker/AIBookReader.AiWorker/AIBookReader.AiWorker.csproj"

COPY . .
WORKDIR "/src/ai-worker/AIBookReader.AiWorker"
RUN dotnet publish "AIBookReader.AiWorker.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: runtime поверх Ollama
FROM ollama/ollama:latest AS runtime

# Определяем ОС базы и ставим ASP.NET Runtime 10 через официальный установщик Microsoft
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl ca-certificates \
 && curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh \
 && bash /tmp/dotnet-install.sh --channel 10.0 --runtime aspnetcore --install-dir /usr/share/dotnet \
 && ln -s /usr/share/dotnet/dotnet /usr/bin/dotnet \
 && rm /tmp/dotnet-install.sh \
 && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV OLLAMA_HOST=http://127.0.0.1:11434
ENV OLLAMA_MODEL=kaelri/hy-mt2:1.8b-q8_0

COPY deploy/ollama-entrypoint.sh /ollama-entrypoint.sh
RUN chmod +x /ollama-entrypoint.sh

EXPOSE 8080 11434
ENTRYPOINT ["/ollama-entrypoint.sh"]