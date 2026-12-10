# نبني واجهة الويب أولاً. لا تُنسخ ملفات .local أو الأسرار إلى الصورة.
FROM node:24.11.1-bookworm-slim AS web
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build

# نفس SDK الذي اختبرنا به المصدر؛ نظام التشغيل Linux وليس runtime Windows المرفق.
FROM mcr.microsoft.com/dotnet/sdk:10.0.100-noble AS build
WORKDIR /src
COPY Directory.Build.props global.json ./
COPY backend/ ./backend/
COPY frontend/src/fonts/ ./frontend/src/fonts/
COPY --from=web /src/frontend/dist/ ./backend/src/CyberLabs.Api/wwwroot/
RUN dotnet publish backend/src/CyberLabs.Api -c Release -r linux-x64 --self-contained false -o /published/app \
 && dotnet publish backend/src/CyberLabs.Transfer -c Release -r linux-x64 --self-contained false -o /published/transfer

# التحديثات التصحيحية لـ.NET10 تأتي من صورة التشغيل؛ لا نستخدم بيئة Development على الإنترنت.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble
USER root
ENV DEBIAN_FRONTEND=noninteractive
RUN apt-get update -o Acquire::Retries=5 && apt-get install -y --no-install-recommends ca-certificates curl gnupg gosu util-linux age libfontconfig1 libfreetype6 libstdc++6 libgomp1 fonts-dejavu-core \
 && mkdir -p /usr/share/postgresql-common/pgdg \
 && curl --fail --silent --show-error https://www.postgresql.org/media/keys/ACCC4CF8.asc -o /usr/share/postgresql-common/pgdg/apt.postgresql.org.asc \
 && echo 'deb [signed-by=/usr/share/postgresql-common/pgdg/apt.postgresql.org.asc] https://apt.postgresql.org/pub/repos/apt noble-pgdg main' > /etc/apt/sources.list.d/pgdg.list \
 && apt-get update -o Acquire::Retries=5 && apt-get install -y --no-install-recommends postgresql-client-18 \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /published/app/ ./
COPY --from=build /published/transfer/ ./transfer/
COPY deploy/render-entrypoint.sh deploy/cloud-command.sh /app/
RUN chmod 755 /app/render-entrypoint.sh /app/cloud-command.sh
ENV ASPNETCORE_ENVIRONMENT=Production Cloud__Enabled=true Cloud__DataRoot=/var/data DOTNET_CLI_TELEMETRY_OPTOUT=1
EXPOSE 10000
ENTRYPOINT ["/app/render-entrypoint.sh"]
