#!/usr/bin/env bash
set -euo pipefail

# Microsoft .NET 10 releases.json, SDK 10.0.405, osx-arm64 tarball.
version=10.0.405
sha512=4930fde3d05c805ea811953d18fdad639dc5b06d865a24a5cbfa19552ec136b5cd30795d73c9cac5df4ec7e3f8c9236df154d2edb3ee3adbee0156f674cf4543
cd "${RUNNER_TEMP:?}"
if [[ ! -f dotnet-sdk.tar.gz ]]; then
    curl --fail --location --silent --show-error --retry 2 --retry-all-errors --max-time 180 \
        "https://builds.dotnet.microsoft.com/dotnet/Sdk/$version/dotnet-sdk-$version-osx-arm64.tar.gz" \
        -o dotnet-sdk.tar.gz
fi
printf '%s  dotnet-sdk.tar.gz\n' "$sha512" | shasum -a 512 -c -
mkdir dotnet
tar -xzf dotnet-sdk.tar.gz -C dotnet
echo "DOTNET_ROOT=$PWD/dotnet" >> "$GITHUB_ENV"
echo "$PWD/dotnet" >> "$GITHUB_PATH"
