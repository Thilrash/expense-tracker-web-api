#!/usr/bin/env bash
# Nightly encrypted PostgreSQL backup, uploaded off-server with rclone
set -euo pipefail

cd "$(dirname "$0")"   # the deploy/ folder: compose file and .env live here

get() { grep "^$1=" .env | cut -d= -f2-; }
AGE_PUBLIC_KEY="$(get AGE_PUBLIC_KEY)"
BACKUP_REMOTE="$(get BACKUP_REMOTE)"

BACKUP_DIR="$HOME/backups"
FILE="$BACKUP_DIR/expense_tracker-$(date -u +%Y%m%d-%H%M%S).sql.gz.age"
mkdir -p "$BACKUP_DIR"

docker compose exec -T db pg_dump -U expense -d expense_tracker --no-owner \
  | gzip \
  | age -r "$AGE_PUBLIC_KEY" > "$FILE"

test -s "$FILE"   # refuse to upload an empty file

rclone copy "$FILE" "$BACKUP_REMOTE"
find "$BACKUP_DIR" -name '*.age' -mtime +7 -delete   # keep 7 days locally
echo "$(date -u +%FT%TZ) backup ok: $(basename "$FILE")"