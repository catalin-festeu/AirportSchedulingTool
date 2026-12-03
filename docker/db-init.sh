#!/bin/sh
set -eu

export PGHOST=airport-tool-db
export PGDATABASE="$POSTGRES_DB" PGUSER="$POSTGRES_USER" PGPASSWORD="$POSTGRES_PASSWORD"

psql -X -v ON_ERROR_STOP=1 -f /db-init/migrations.sql

has_airlines=$(psql -X -v ON_ERROR_STOP=1 -Atc 'SELECT EXISTS (SELECT 1 FROM "Airlines")')
if [ "$has_airlines" = f ]; then
    psql -X -v ON_ERROR_STOP=1 -f /db-init/seed.sql
else
    printf '%s\n' 'The database already contains data. Skipping the demo seed.'
fi
