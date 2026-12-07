#!/usr/bin/env bash
set -euo pipefail

export DOTNET_ROOT="$PWD/.dotnet"
export DOTNET_MULTILEVEL_LOOKUP=0
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

echo "Installing .NET 8 SDK..."
curl --proto '=https' --tlsv1.2 -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
bash dotnet-install.sh --channel 8.0 --install-dir "$DOTNET_ROOT"

echo "Building Tailwind CSS..."
if [[ ! -d node_modules ]]; then
  npm ci --ignore-scripts --no-audit --no-fund
fi
npm run css:build

echo "Publishing Blazor WebAssembly (.NET 8)..."
"$DOTNET_ROOT/dotnet" --version
"$DOTNET_ROOT/dotnet" publish Cardbooth/Cardbooth.csproj -c Release -o release
