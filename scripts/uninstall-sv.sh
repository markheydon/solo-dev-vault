#!/usr/bin/env bash
set -euo pipefail

success() {
  echo "$1"
  exit 0
}

home_dir() {
  if [[ -n "${SV_INSTALL_HOME:-}" ]]; then
    echo "$SV_INSTALL_HOME"
  else
    echo "${HOME:?}"
  fi
}

linux_binary_path() {
  echo "$(home_dir)/.local/bin/sv"
}

linux_support_dir() {
  echo "$(home_dir)/.local/share/solo-dev-vault"
}

linux_receipt_path() {
  echo "$(linux_support_dir)/install-receipt.txt"
}

read_receipt_product() {
  local receipt="$1"
  if [[ ! -f "$receipt" ]]; then
    return 1
  fi
  local line
  while IFS= read -r line || [[ -n "$line" ]]; do
    if [[ "$line" == product=solo-dev-vault ]]; then
      return 0
    fi
  done < "$receipt"
  return 1
}

read_receipt_binary() {
  local receipt="$1"
  local line
  while IFS= read -r line || [[ -n "$line" ]]; do
    if [[ "$line" == binary=* ]]; then
      echo "${line#binary=}"
      return 0
    fi
  done < "$receipt"
  return 1
}

main() {
  local support_dir receipt dest fixed_dest receipt_binary removing
  support_dir="$(linux_support_dir)"
  receipt="$(linux_receipt_path)"
  fixed_dest="$(linux_binary_path)"

  if [[ ! -f "$support_dir/uninstall-sv.sh" ]]; then
    success "sv was not installed."
  fi

  if ! read_receipt_product "$receipt"; then
    success "sv was not installed."
  fi

  receipt_binary="$(read_receipt_binary "$receipt" || true)"
  if [[ "$receipt_binary" != "$fixed_dest" ]]; then
    success "sv was not installed."
  fi

  if [[ -n "${SV_UNINSTALL_STOP_BEFORE_RENAME:-}" ]] && [[ -n "${SV_INSTALL_FIXTURE:-}" ]]; then
    exit 0
  fi

  if [[ -f "$fixed_dest" ]]; then
    removing="${fixed_dest}.removing"
    rm -f "$removing"
    mv -f "$fixed_dest" "$removing"
    rm -f "$removing"
  fi

  rm -f "$receipt"
  rm -f "$support_dir/uninstall-sv.sh"

  success "sv was removed."
}

main "$@"