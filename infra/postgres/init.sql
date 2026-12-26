\getenv app_password COOKAPP_PASSWORD
CREATE ROLE cookapp LOGIN PASSWORD :'app_password';

GRANT CONNECT ON DATABASE cookapp TO cookapp;
GRANT USAGE, CREATE ON SCHEMA public TO cookapp;
