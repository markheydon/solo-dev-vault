#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

fatal() {
  echo "$1" >&2
  exit 1
}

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

resolve_rid() {
  if [[ -n "${SV_INSTALL_RID:-}" ]]; then
    echo "$SV_INSTALL_RID"
    return 0
  fi

  local machine
  machine="$(uname -m)"
  case "$machine" in
    x86_64|amd64) echo "linux-x64" ;;
    aarch64|arm64) echo "linux-arm64" ;;
    *) fatal "The release cannot be obtained." ;;
  esac
}

asset_name_for_rid() {
  case "$1" in
    linux-x64) echo "sv-linux-x64" ;;
    linux-arm64) echo "sv-linux-arm64" ;;
    win-x64) echo "sv-win-x64.exe" ;;
    win-arm64) echo "sv-win-arm64.exe" ;;
    *) fatal "The release cannot be obtained." ;;
  esac
}

linux_binary_path() {
  echo "$(home_dir)/.local/bin/sv"
}

linux_support_dir() {
  echo "$(home_dir)/.local/share/solo-vault"
}

linux_receipt_path() {
  echo "$(linux_support_dir)/install-receipt.txt"
}

path_contains_dir() {
  local dir="$1"
  local path_var="${2:-$PATH}"
  local part
  IFS=':' read -ra parts <<< "$path_var"
  for part in "${parts[@]}"; do
    if [[ "$part" == "$dir" ]]; then
      return 0
    fi
  done
  return 1
}

first_sv_on_path() {
  local path_var="$1"
  local part candidate
  IFS=':' read -ra parts <<< "$path_var"
  for part in "${parts[@]}"; do
  [[ -z "$part" ]] && continue
    candidate="$part/sv"
    if [[ -x "$candidate" ]]; then
      echo "$candidate"
      return 0
    fi
  done
  return 1
}

read_receipt_product() {
  local receipt="$1"
  if [[ ! -f "$receipt" ]]; then
    return 1
  fi
  local line
  while IFS= read -r line || [[ -n "$line" ]]; do
    if [[ "$line" == product=solo-vault ]]; then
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

version_line_identity() {
  local line="$1"
  if [[ "$line" == sv\ * ]]; then
    echo "${line#sv }"
  fi
}

is_finished_identity() {
  local identity="$1"
  [[ "$identity" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]
}

parse_semver() {
  local identity="$1"
  local major minor patch
  IFS='.' read -r major minor patch <<< "$identity"
  echo "$major $minor $patch"
}

compare_finished_identities() {
  local left="$1"
  local right="$2"
  local lmaj lmin lpat rmaj rmin rpat
  read -r lmaj lmin lpat <<< "$(parse_semver "$left")"
  read -r rmaj rmin rpat <<< "$(parse_semver "$right")"
  if (( lmaj != rmaj )); then
    (( lmaj > rmaj )) && echo "greater" && return 0
    echo "less" && return 0
  fi
  if (( lmin != rmin )); then
    (( lmin > rmin )) && echo "greater" && return 0
    echo "less" && return 0
  fi
  if (( lpat != rpat )); then
    (( lpat > rpat )) && echo "greater" && return 0
    echo "less" && return 0
  fi
  echo "equal"
}

identity_from_binary() {
  local binary="$1"
  local line
  line="$("$binary" --version 2>/dev/null | head -n 1)"
  version_line_identity "$line"
}

write_receipt() {
  local receipt="$1"
  local binary="$2"
  mkdir -p "$(dirname "$receipt")"
  {
    echo "product=solo-vault"
    echo "binary=$binary"
  } > "$receipt"
}

verify_checksum() {
  local sums_file="$1"
  local asset_name="$2"
  local file_path="$3"
  if [[ ! -f "$sums_file" ]]; then
  return 1
  fi
  local expected actual line digest name
  expected=""
  while IFS= read -r line || [[ -n "$line" ]]; do
    digest="${line%%  *}"
    name="${line#*  }"
    if [[ "$name" == "$asset_name" ]]; then
      expected="$digest"
      break
    fi
  done < "$sums_file"
  if [[ -z "$expected" ]]; then
    return 1
  fi
  actual="$(sha256sum "$file_path" | awk '{print $1}')"
  [[ "$actual" == "$expected" ]]
}

copy_asset() {
  local source="$1"
  local dest="$2"
  if ! cp "$source" "$dest" 2>/dev/null; then
    fatal "The release cannot be obtained."
  fi
}

fetch_asset() {
  local url="$1"
  local dest="$2"
  curl -fsSL "$url" -o "$dest"
}

main() {
  local home rid asset_name dest support_dir receipt sums_url asset_url tmp sums_file
  home="$(home_dir)"
  rid="$(resolve_rid)"
  asset_name="$(asset_name_for_rid "$rid")"
  dest="$(linux_binary_path)"
  support_dir="$(linux_support_dir)"
  receipt="$(linux_receipt_path)"

  local bin_dir
  bin_dir="$(dirname "$dest")"
  if ! path_contains_dir "$bin_dir" "${PATH:-}"; then
    fatal "sv cannot be started by name."
  fi

  if [[ -f "$dest" ]] && ! read_receipt_product "$receipt"; then
    fatal "The name sv is already taken."
  fi

  local first_sv
  if first_sv="$(first_sv_on_path "${PATH:-}")"; then
    if [[ "$first_sv" != "$dest" ]]; then
      fatal "The name sv is already taken."
    fi
  fi

  mkdir -p "$bin_dir" "$support_dir"
  tmp="$(mktemp "$bin_dir/.sv-download.XXXXXX")"
  sums_file="$(mktemp "$bin_dir/.sv-sums.XXXXXX")"

  if [[ -n "${SV_INSTALL_FIXTURE:-}" ]]; then
    copy_asset "$SV_INSTALL_FIXTURE/SHA256SUMS" "$sums_file"
    copy_asset "$SV_INSTALL_FIXTURE/$asset_name" "$tmp"
  else
    sums_url="https://github.com/markheydon/solo-vault/releases/latest/download/SHA256SUMS"
    asset_url="https://github.com/markheydon/solo-vault/releases/latest/download/$asset_name"
    if ! fetch_asset "$sums_url" "$sums_file"; then
      rm -f "$tmp" "$sums_file"
      fatal "The release cannot be obtained."
    fi
    if ! fetch_asset "$asset_url" "$tmp"; then
      rm -f "$tmp" "$sums_file"
      fatal "The release cannot be obtained."
    fi
  fi

  if ! verify_checksum "$sums_file" "$asset_name" "$tmp"; then
    rm -f "$tmp" "$sums_file"
    fatal "The release cannot be obtained. The checksum check failed."
  fi

  chmod +x "$tmp"

  local version_line candidate_identity
  version_line="$("$tmp" --version 2>/dev/null | head -n 1)"
  candidate_identity="$(version_line_identity "$version_line")"
  if ! is_finished_identity "$candidate_identity"; then
    rm -f "$tmp" "$sums_file"
    fatal "The release cannot be obtained."
  fi

  if [[ -f "$dest" ]] && read_receipt_product "$receipt"; then
    local installed_identity compare
    installed_identity="$(identity_from_binary "$dest")"
    if [[ -n "$installed_identity" ]]; then
      if is_finished_identity "$installed_identity"; then
        compare="$(compare_finished_identities "$installed_identity" "$candidate_identity")"
        if [[ "$compare" == "equal" ]]; then
          rm -f "$tmp" "$sums_file"
          success "Installed sv $candidate_identity. Open a new terminal to start sv."
        fi
        if [[ "$compare" == "greater" ]]; then
          rm -f "$tmp" "$sums_file"
          success "sv $installed_identity is already installed."
        fi
      fi
    fi
  fi

  mv -f "$tmp" "$dest"
  chmod +x "$dest"
  rm -f "$sums_file"

  write_receipt "$receipt" "$dest"
  cp "$SCRIPT_DIR/uninstall-sv.sh" "$support_dir/uninstall-sv.sh"
  chmod +x "$support_dir/uninstall-sv.sh"

  success "Installed sv $candidate_identity. Open a new terminal to start sv."
}

main "$@"