# Dockerfile for MySQL 8.4 Database (jatetxea_db)
FROM mysql:8.4

# Set database default name (password is provided via environment / .env)
ENV MYSQL_DATABASE=jatetxea_db

# Copy initial database structure (DDL) and seed records (DML)
COPY db/01_egitura_schema.sql /docker-entrypoint-initdb.d/01_egitura_schema.sql
COPY db/02_hasierako_datuak.sql /docker-entrypoint-initdb.d/02_hasierako_datuak.sql

# MySQL 8.4 removed --default-authentication-plugin; use --mysql-native-password=ON
CMD ["--mysql-native-password=ON", "--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci"]

EXPOSE 3306
