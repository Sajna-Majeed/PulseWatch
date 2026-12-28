FROM node:24-alpine AS build
WORKDIR /app
COPY frontend/pulsewatch-web/package.json frontend/pulsewatch-web/package-lock.json ./
RUN npm ci
COPY frontend/pulsewatch-web/ ./
RUN npm run build

FROM nginx:1.27-alpine
COPY deploy/nginx.conf /etc/nginx/conf.d/default.conf
COPY deploy/web-config.json /usr/share/nginx/html/config.json
COPY --from=build /app/dist/pulsewatch-web/browser /usr/share/nginx/html
EXPOSE 80
