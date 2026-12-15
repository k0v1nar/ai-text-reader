#!/usr/bin/env bash
set -e

echo "[entrypoint] Starting Ollama server..."
ollama serve &

echo "[entrypoint] Waiting for Ollama to become ready..."
for i in $(seq 1 60); do
    if curl -sSf http://127.0.0.1:11434/api/tags >/dev/null 2>&1; then
        echo "[entrypoint] Ollama is up."
        break
    fi
    sleep 2
done

MODEL="${OLLAMA_MODEL:-kaelri/hy-mt2:1.8b-q8_0}"
echo "[entrypoint] Ensuring model '$MODEL' is present..."
ollama pull "$MODEL" || echo "[entrypoint] WARN: pull failed, will retry on first request."

echo "[entrypoint] Starting AI Worker..."
exec dotnet AIBookReader.AiWorker.dll