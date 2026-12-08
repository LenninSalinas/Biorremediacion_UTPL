# Imagen oficial de Node.js
FROM node:24-bookworm-slim

# Directorio de trabajo
WORKDIR /app

# Copiar archivos de dependencias
COPY package.json package-lock.json ./

# Instalar dependencias
RUN npm ci --omit=dev

# Copiar la aplicación actual
COPY --chown=node:node server.js ./
COPY --chown=node:node public/ ./public/
COPY --chown=node:node src/ ./src/

# Ejecutar con un usuario sin privilegios
USER node

# Puerto de la aplicación
EXPOSE 3000

# Iniciar el servidor
CMD ["node", "server.js"]
