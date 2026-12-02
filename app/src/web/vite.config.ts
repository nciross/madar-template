import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

// Aspire supplies the API address and the port.
const api = process.env.services__api__http__0 ?? "http://localhost:5180";

export default defineConfig({
  plugins: [react()],
  server: {
    port: Number(process.env.PORT ?? 5173),
    proxy: { "/api": api },
  },
});
