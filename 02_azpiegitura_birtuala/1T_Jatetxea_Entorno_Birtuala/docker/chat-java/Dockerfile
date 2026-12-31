# Multi-stage Dockerfile for canonical Java NDJSON internal chat server (:5555)
# Build context must be the repository root (.)
FROM maven:3.9-eclipse-temurin-21 AS build
WORKDIR /src

COPY 01_aplikazioak/txat_java_app/TxatAplikazioa/pom.xml 01_aplikazioak/txat_java_app/TxatAplikazioa/pom.xml
RUN mvn -B -f 01_aplikazioak/txat_java_app/TxatAplikazioa/pom.xml dependency:go-offline

COPY 01_aplikazioak/txat_java_app/TxatAplikazioa/src 01_aplikazioak/txat_java_app/TxatAplikazioa/src
RUN mvn -B -f 01_aplikazioak/txat_java_app/TxatAplikazioa/pom.xml package -DskipTests

FROM eclipse-temurin:21-jre-alpine AS runtime
RUN addgroup -S app && adduser -S app -G app
WORKDIR /app
RUN mkdir -p /app/data && chown -R app:app /app

# Copy the shaded server JAR (maven-shade-plugin finalName=txat-zerbitzaria)
COPY --from=build /src/01_aplikazioak/txat_java_app/TxatAplikazioa/target/txat-zerbitzaria.jar /app/txat-zerbitzaria.jar
RUN chown app:app /app/txat-zerbitzaria.jar

USER app

ENV TXAT_PORT=5555
EXPOSE 5555

ENTRYPOINT ["java", "-jar", "/app/txat-zerbitzaria.jar"]
