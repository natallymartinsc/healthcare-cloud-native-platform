#!/bin/sh
# Runs once, on first start with an empty volume. Creates one database and one login role per
# service (ADR-0007): each service can only reach its own database.
set -eu

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
  -v patient_pw="$PATIENT_DB_PASSWORD" -v device_pw="$DEVICE_DB_PASSWORD" <<'EOSQL'
CREATE ROLE patient_service LOGIN PASSWORD :'patient_pw';
CREATE DATABASE patients OWNER patient_service;
REVOKE ALL ON DATABASE patients FROM PUBLIC;

CREATE ROLE device_service LOGIN PASSWORD :'device_pw';
CREATE DATABASE devices OWNER device_service;
REVOKE ALL ON DATABASE devices FROM PUBLIC;
EOSQL
