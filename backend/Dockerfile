FROM node:22-alpine

WORKDIR /app

# Copy standalone backend and shared Unity SSOT data/localization assets
COPY backend/ ./backend/
COPY Assets/Resources/Data/ ./Assets/Resources/Data/
COPY Assets/Resources/Localization/ ./Assets/Resources/Localization/

RUN chown -R node:node /app

WORKDIR /app/backend

ENV NODE_ENV=production \
    HOST=0.0.0.0 \
    PORT=8787

EXPOSE 8787

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD node -e "fetch('http://127.0.0.1:' + (process.env.PORT || 8787) + '/health').then(r => process.exit(r.ok ? 0 : 1)).catch(() => process.exit(1))"

USER node

CMD ["node", "src/server/index.mjs"]
