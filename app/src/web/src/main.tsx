import { MsalProvider } from "@azure/msal-react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { App } from "./app/App";
import { createAuth } from "./app/auth";
import "./styles/tokens.css";
import "./styles/app.css";

const root = document.getElementById("root");
if (!root) {
  throw new Error("Missing #root element");
}

const reactRoot = createRoot(root);
const queryClient = new QueryClient();

try {
  const msal = await createAuth();
  reactRoot.render(
    <StrictMode>
      <MsalProvider instance={msal}>
        <QueryClientProvider client={queryClient}>
          <App />
        </QueryClientProvider>
      </MsalProvider>
    </StrictMode>,
  );
} catch (error) {
  console.error(error);
  reactRoot.render(
    <main className="page">
      <h1>MadarApp</h1>
      <p role="alert">Sign-in is not available. Try again later or contact the app owner.</p>
    </main>,
  );
}
