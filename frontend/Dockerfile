FROM node:24-alpine AS build
WORKDIR /src
COPY frontend/package*.json frontend/
RUN npm ci --prefix frontend
COPY frontend/ frontend/
COPY css/ css/
COPY images/sergio.jpg images/
RUN npm run --prefix frontend build

FROM nginx:stable-alpine
COPY frontend/nginx.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /src/frontend/dist /usr/share/nginx/html
EXPOSE 80
