#!/usr/bin/env bash
# Blender 4.3.2, ta sama wersja, w której powstało nowe miasto. Suma kontrolna z download.blender.org.
set -euo pipefail
sudo apt-get update -qq
sudo apt-get install -y -qq libxrender1 libxi6 libxkbcommon0 libxkbcommon-x11-0 libsm6 libgl1 libegl1 libxfixes3 libxxf86vm1 >/dev/null
cd "${RUNNER_TEMP:?}"
curl --fail --silent --show-error --location --retry 4 --output blender.tar.xz https://download.blender.org/release/Blender4.3/blender-4.3.2-linux-x64.tar.xz
printf '%s  blender.tar.xz\n' 4da1c956673c0485e63054e563ee69198cc8f80d8157dd7592dffc8a6a5592e6 | sha256sum --check --strict
mkdir -p blender
tar xf blender.tar.xz -C blender --strip-components=1
rm blender.tar.xz
blender/blender -b --version | head -n 1
