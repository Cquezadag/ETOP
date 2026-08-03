# Build stage
FROM node:20-alpine AS build
WORKDIR /app

# Copy package files and install dependencies
COPY client/package*.json ./
RUN npm install

# Copy source code and build
COPY client/ ./
RUN npm run build

# Serve stage
FROM nginx:alpine
# Copy compiled assets from build stage to Nginx default html folder
COPY --from=build /app/dist /usr/share/nginx/html
# Copy custom nginx configuration
COPY client/nginx.conf /etc/nginx/conf.d/default.conf

# Expose port 80
EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
