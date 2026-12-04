# Frontend de Caja ISP (Angular 22). Contexto de build: carpeta Frontend/
#   docker build -t cajaisp-frontend ./Frontend

# ---- build ----------------------------------------------------------------------
FROM node:24-alpine AS build
WORKDIR /app
ENV NG_CLI_ANALYTICS=false

# Dependencias exactas del package-lock (en caché mientras no cambien package*.json).
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund

COPY . .
RUN npx ng build --configuration production

# ---- runtime: nginx sirve el build y hace proxy de /api a la API ----------------
FROM nginx:1.28-alpine AS runtime

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/caja-isp/browser /usr/share/nginx/html

EXPOSE 80
