#!/usr/bin/env bash
set -euo pipefail

# The hosted Noble image puts its signed Ubuntu mirrors in this deb822 file.
# The desktop verification tools come from Ubuntu, independent of vendor feeds.
sources=/etc/apt/sources.list.d/ubuntu.sources
test -s "$sources"
options=(-o "Dir::Etc::sourcelist=$sources" -o Dir::Etc::sourceparts=- -o Acquire::Retries=3)
sudo apt-get "${options[@]}" -o APT::Update::Error-Mode=any update
sudo apt-get "${options[@]}" install -y "$@"
