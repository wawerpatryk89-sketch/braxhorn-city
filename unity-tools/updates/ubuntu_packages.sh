#!/usr/bin/env bash
# Install only the distribution packages needed by the selected build tool.
# APT configuration is scoped to this invocation. Never change system sources.
set -euo pipefail
case "${1:-}" in
  blender) packages=(zstd xz-utils libgl1 libxi6 libxrender1) ;;
  ffmpeg) packages=(ffmpeg) ;;
  *) echo 'Expected blender or ffmpeg' >&2; exit 2 ;;
esac
missing=()
for pkg in "${packages[@]}"; do
  if [[ "$(dpkg-query -W -f='${Status}' "$pkg" 2>/dev/null || true)" != 'install ok installed' ]]; then
    missing+=("$pkg")
  fi
done
if (( ${#missing[@]} )); then
  # #85 failed on packages.microsoft.com/InRelease although none of these
  # dependencies use that repository. Only use Ubuntu's signed sources.
  sources=/etc/apt/sources.list.d/ubuntu.sources
  if [[ ! -s "$sources" ]]; then
    source /etc/os-release
    [[ "$ID" == ubuntu && "$VERSION_CODENAME" =~ ^[a-z]+$ ]]
    keyring=/usr/share/keyrings/ubuntu-archive-keyring.gpg
    test -r "$keyring"
    sources=$(mktemp --suffix=.list)
    trap 'rm -f -- "$sources"' EXIT
    printf 'deb [signed-by=%s] https://archive.ubuntu.com/ubuntu %s main restricted universe multiverse\n' \
      "$keyring" "$VERSION_CODENAME" "$keyring" "$VERSION_CODENAME-updates" > "$sources"
    printf 'deb [signed-by=%s] https://security.ubuntu.com/ubuntu %s-security main restricted universe multiverse\n' \
      "$keyring" "$VERSION_CODENAME" >> "$sources"
    chmod 644 "$sources"
  fi
  opts=(-o "Dir::Etc::sourcelist=$sources" -o Dir::Etc::sourceparts=- -o Acquire::Retries=3
        -o APT::Update::Error-Mode=any -o Acquire::AllowInsecureRepositories=false
        -o APT::Get::AllowUnauthenticated=false)
  echo "BRAX_UBUNTU_DEPS tool=$1 missing=${missing[*]} signed_ubuntu_only=true"
  sudo apt-get "${opts[@]}" update -qq
  sudo apt-get "${opts[@]}" install -y --no-install-recommends "${missing[@]}"
fi
for pkg in "${packages[@]}"; do
  [[ "$(dpkg-query -W -f='${Status}' "$pkg")" == 'install ok installed' ]]
done
if [[ "$1" == blender ]]; then
  zstd --version >/dev/null
  xz --version >/dev/null
else
  ffmpeg -version >/dev/null
  ffprobe -version >/dev/null
fi
echo "BRAX_UBUNTU_DEPS tool=$1 packages_verified=${#packages[@]}"
