#!/usr/bin/env bash
# Creates the key that signs the Android app, and gives it to GitHub. Run this once, ever.
# Usage: create-signing-key.sh <folder for the backup>
set -euo pipefail

folder=${1:?"Usage: create-signing-key.sh <folder for the backup>"}
key="$folder/wardrobe-manager-signing-key.p12"
password_file="$folder/wardrobe-manager-signing-key-password.txt"

if [ -e "$key" ] || [ -e "$password_file" ]; then
  echo "There is already a key in $folder. A new one could never update apps signed with the old one, so nothing was changed." >&2
  exit 1
fi
if gh secret list | grep -q '^ANDROID_KEYSTORE'; then
  echo "GitHub already has a signing key, so nothing was changed." >&2
  exit 1
fi

umask 077
mkdir -p "$folder"
KEYSTORE_PASSWORD=$(openssl rand -hex 24)
export KEYSTORE_PASSWORD
printf '%s\n' "$KEYSTORE_PASSWORD" > "$password_file"
keytool -genkeypair -storetype PKCS12 -keystore "$key" -storepass:env KEYSTORE_PASSWORD \
  -alias wardrobe-manager -keyalg RSA -keysize 4096 -validity 36500 -dname "CN=Wardrobe Manager"

base64 -w0 "$key" | gh secret set ANDROID_KEYSTORE
gh secret set ANDROID_KEYSTORE_PASSWORD < "$password_file"

echo "Done. The key and its password are in $folder."
echo "Keep both somewhere safe. Without them, nobody can update an installed app."
