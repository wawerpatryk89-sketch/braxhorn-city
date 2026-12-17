#!/bin/bash
set -eu
cd "$(dirname "$0")"
mkdir -p obj
sed '/^public static class BraxPortfelHud/,$d' ../../../../unity-city/Assets/Claude/Runtime/BraxPortfel.cs >obj/Portfel.cs
dotnet run --project Port.csproj
