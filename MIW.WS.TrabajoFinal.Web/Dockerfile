FROM node:22-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

FROM nginx:alpine AS final
RUN apk add --no-cache openssl
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY --chmod=755 nginx/10-certificate.sh /docker-entrypoint.d/10-certificate.sh
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
EXPOSE 443
