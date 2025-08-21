FROM node:20-alpine
WORKDIR /app
COPY package*.json ./
RUN npm i -g pnpm && pnpm i --frozen-lockfile || npm i
COPY . .
RUN npm run build
EXPOSE 3000
CMD ["npm","run","start"]