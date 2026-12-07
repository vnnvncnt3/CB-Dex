#!/usr/bin/env bash
set -euo pipefail

echo "Installing .NET 8 SDK..."
curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
bash dotnet-install.sh --channel 8.0 --install-dir .dotnet

export PATH="$PWD/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

echo "Building Tailwind CSS..."
npm ci --no-audit --no-fund
npm run css:build

echo "Publishing Blazor WebAssembly (.NET 8)..."
dotnet --version
dotnet publish Cardbooth/Cardbooth.csproj -c Release -o release
