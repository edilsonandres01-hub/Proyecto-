# syntax=docker/dockerfile:1

FROM node:22-bookworm-slim AS deps
WORKDIR /app
COPY package.json package-lock.json ./
COPY apps/web/package.json apps/web/
COPY packages/core/package.json packages/core/
COPY packages/agents/package.json packages/agents/
COPY packages/adapters/package.json packages/adapters/
COPY packages/db/package.json packages/db/
COPY packages/meeting/package.json packages/meeting/
COPY apps/meeting-desktop/package.json apps/meeting-desktop/
RUN npm ci

FROM node:22-bookworm-slim AS builder
WORKDIR /app
COPY --from=deps /app/node_modules ./node_modules
COPY . .
ARG NEXT_PUBLIC_MEETING_API_URL=http://localhost:5088
ARG NEXT_PUBLIC_TENANT_ID=default
ARG NEXT_PUBLIC_MEETING_SELF_NAME=Host
ENV NEXT_PUBLIC_MEETING_API_URL=$NEXT_PUBLIC_MEETING_API_URL
ENV NEXT_PUBLIC_TENANT_ID=$NEXT_PUBLIC_TENANT_ID
ENV NEXT_PUBLIC_MEETING_SELF_NAME=$NEXT_PUBLIC_MEETING_SELF_NAME
ENV NEXT_TELEMETRY_DISABLED=1
# Prisma client for commerce routes bundled into the same Next app
RUN npm run db:generate -w @pymebot/db
RUN npm run build -w @pymebot/adapters
RUN npm run build -w @pymebot/agents
RUN npm run build -w @pymebot/meeting
RUN npm run build -w web

FROM node:22-bookworm-slim AS runner
WORKDIR /app
ENV NODE_ENV=production
ENV NEXT_TELEMETRY_DISABLED=1
ENV PORT=3000
ENV HOSTNAME=0.0.0.0
COPY --from=builder /app/apps/web/.next/standalone ./
COPY --from=builder /app/apps/web/.next/static ./apps/web/.next/static
COPY --from=builder /app/apps/web/public ./apps/web/public
EXPOSE 3000
CMD ["node", "apps/web/server.js"]
