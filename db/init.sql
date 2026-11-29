-- Development-only roles. Custodian connects with one credential per database role and
-- never as the owner; the owner creates the tables and installs Custodian's own schema.
-- Passwords equal the role names because this database lives in a throwaway container.

CREATE ROLE app_owner     LOGIN PASSWORD 'app_owner'     NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
CREATE ROLE app_reader    LOGIN PASSWORD 'app_reader'    NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
CREATE ROLE app_writer    LOGIN PASSWORD 'app_writer'    NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
CREATE ROLE app_privacy   LOGIN PASSWORD 'app_privacy'   NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
CREATE ROLE app_retention LOGIN PASSWORD 'app_retention' NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
CREATE ROLE app_batch     LOGIN PASSWORD 'app_batch'     NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;

CREATE DATABASE guitarstore OWNER app_owner;

\connect guitarstore

-- Least privilege on every table the owner creates later. No app role owns a table, so none can bypass row-level security.
ALTER DEFAULT PRIVILEGES FOR ROLE app_owner IN SCHEMA public GRANT SELECT                         ON TABLES TO app_reader;
ALTER DEFAULT PRIVILEGES FOR ROLE app_owner IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO app_writer;
ALTER DEFAULT PRIVILEGES FOR ROLE app_owner IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO app_privacy;
ALTER DEFAULT PRIVILEGES FOR ROLE app_owner IN SCHEMA public GRANT SELECT, UPDATE, DELETE         ON TABLES TO app_retention;
ALTER DEFAULT PRIVILEGES FOR ROLE app_owner IN SCHEMA public GRANT SELECT, INSERT, UPDATE         ON TABLES TO app_batch;

ALTER DEFAULT PRIVILEGES FOR ROLE app_owner IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO app_reader, app_writer, app_privacy, app_retention, app_batch;
