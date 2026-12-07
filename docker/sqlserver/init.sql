-- Inicialización de SQL Server para Carburo (idempotente: se puede ejecutar varias veces).
-- Una base de datos por microservicio, cada una con su propio login con permisos SOLO sobre ella
-- ("database per service"). Las contraseñas llegan como variables de entorno de sqlcmd.

------------------------------------------------------------ Data
IF DB_ID(N'CarburoData') IS NULL CREATE DATABASE CarburoData;
GO
IF SUSER_ID(N'carburo_data') IS NULL
    CREATE LOGIN carburo_data WITH PASSWORD = N'$(DATA_DB_PASSWORD)', DEFAULT_DATABASE = CarburoData;
ELSE
    ALTER LOGIN carburo_data WITH PASSWORD = N'$(DATA_DB_PASSWORD)';
GO
USE CarburoData;
IF USER_ID(N'carburo_data') IS NULL CREATE USER carburo_data FOR LOGIN carburo_data;
ALTER ROLE db_owner ADD MEMBER carburo_data;
GO

------------------------------------------------------------ Auth
USE master;
IF DB_ID(N'CarburoAuth') IS NULL CREATE DATABASE CarburoAuth;
GO
IF SUSER_ID(N'carburo_auth') IS NULL
    CREATE LOGIN carburo_auth WITH PASSWORD = N'$(AUTH_DB_PASSWORD)', DEFAULT_DATABASE = CarburoAuth;
ELSE
    ALTER LOGIN carburo_auth WITH PASSWORD = N'$(AUTH_DB_PASSWORD)';
GO
USE CarburoAuth;
IF USER_ID(N'carburo_auth') IS NULL CREATE USER carburo_auth FOR LOGIN carburo_auth;
ALTER ROLE db_owner ADD MEMBER carburo_auth;
GO

------------------------------------------------------------ Logs
USE master;
IF DB_ID(N'CarburoLogs') IS NULL CREATE DATABASE CarburoLogs;
GO
IF SUSER_ID(N'carburo_logs') IS NULL
    CREATE LOGIN carburo_logs WITH PASSWORD = N'$(LOGS_DB_PASSWORD)', DEFAULT_DATABASE = CarburoLogs;
ELSE
    ALTER LOGIN carburo_logs WITH PASSWORD = N'$(LOGS_DB_PASSWORD)';
GO
USE CarburoLogs;
IF USER_ID(N'carburo_logs') IS NULL CREATE USER carburo_logs FOR LOGIN carburo_logs;
ALTER ROLE db_owner ADD MEMBER carburo_logs;
GO

PRINT 'Carburo: bases de datos y logins listos.';
