# syntax=docker/dockerfile:1

# ---- Build stage ----------------------------------------------------------
# Build context is the repository root (see docker-compose.yml).
FROM node:22-alpine AS build
WORKDIR /app

# Install dependencies first (cache-friendly: only re-runs when the lockfile changes).
COPY web/package.json web/package-lock.json ./
RUN npm ci --no-audit --no-fund

COPY web/ ./
RUN npm run build

# ---- Runtime stage --------------------------------------------------------
FROM nginx:1.27-alpine
COPY web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
