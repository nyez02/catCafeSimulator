import http from "node:http";
import { createAppHandler } from "./router.mjs";

const PORT = Number(process.env.PORT || 8787);
const HOST = process.env.HOST || "0.0.0.0";

const server = http.createServer(createAppHandler());

server.listen(PORT, HOST, () => {
  console.log(`[cat-cafe-backend] Listening on http://${HOST}:${PORT}`);
});

function shutdown() {
  console.log("[cat-cafe-backend] Shutting down gracefully...");
  server.close(() => process.exit(0));
}

process.on("SIGINT", shutdown);
process.on("SIGTERM", shutdown);
