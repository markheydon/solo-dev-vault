#!/usr/bin/env bash
set -euo pipefail

WORKSPACE_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
INSTALL_SCRIPT="${WORKSPACE_ROOT}/install-sv.sh"

curl -fsSL -o "${INSTALL_SCRIPT}" \
  https://raw.githubusercontent.com/markheydon/solo-dev-vault/main/scripts/install-sv.sh
chmod +x "${INSTALL_SCRIPT}"
"${INSTALL_SCRIPT}"

echo "Installed $( "${HOME}/.local/bin/sv" --version 2>/dev/null || echo 'sv' ). Open a new terminal to run sv by name."