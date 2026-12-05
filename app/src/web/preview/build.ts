// Builds the app's screens for Madar's preview, and a page that shows them on their own for a picture.
// Usage: bun preview/build.ts <artifact folder> <picture folder>
// The screens bundle has the shape Madar's preview frame expects: React and React Query come from the
// frame (window.madarVendor), sign-in is replaced by a stub, the styles are carried inside the script, and
// the app renders into window.madarRoot. Only the app's own sources are compiled; none of it runs here.
import { mkdirSync, rmSync, writeFileSync } from "node:fs";
import { join, resolve } from "node:path";
import type { BunPlugin } from "bun";

const [artifactFolder, pictureFolder] = process.argv.slice(2);
if (!artifactFolder || !pictureFolder) {
  throw new Error("Usage: bun preview/build.ts <artifact folder> <picture folder>");
}

const web = resolve(import.meta.dir, "..");
const source = join(web, "src");

const vendor = new Set([
  "react",
  "react-dom",
  "react-dom/client",
  "react/jsx-runtime",
  "react/jsx-dev-runtime",
  "@tanstack/react-query",
]);

const stubs: Record<string, string> = {
  "@azure/msal-react": `
    export const MsalProvider = ({ children }) => children;
    export const AuthenticatedTemplate = ({ children }) => children;
    export const UnauthenticatedTemplate = () => null;
    const account = { name: "Preview user", username: "preview", idTokenClaims: { roles: [] } };
    export const useMsal = () => ({ instance: { getActiveAccount: () => account }, accounts: [account] });
    export const useIsAuthenticated = () => true;`,
  "@azure/msal-browser": `
    export class PublicClientApplication {}
    export class InteractionRequiredAuthError extends Error {}`,
};

const authStub = `
  export const createAuth = async () => ({});
  export const signIn = async () => {};
  export const signOut = async () => {};
  export const getAccessToken = async () => "preview";`;

const preview: BunPlugin = {
  name: "madar-preview",
  setup(build) {
    build.onResolve({ filter: /.*/ }, (args) => {
      if (vendor.has(args.path)) {
        return { path: args.path, namespace: "vendor" };
      }
      if (args.path in stubs) {
        return { path: args.path, namespace: "stub" };
      }
      return undefined;
    });
    build.onLoad({ filter: /.*/, namespace: "vendor" }, ({ path }) => ({
      contents:
        path === "react/jsx-dev-runtime"
          ? `const r = window.madarVendor["react/jsx-runtime"]; module.exports = { ...r, jsxDEV: (t, p, k) => r.jsx(t, p, k) };`
          : `module.exports = window.madarVendor[${JSON.stringify(path)}];`,
      loader: "js",
    }));
    build.onLoad({ filter: /.*/, namespace: "stub" }, ({ path }) => ({
      contents: stubs[path] ?? "",
      loader: "js",
    }));
    build.onLoad({ filter: /[\\/]src[\\/]app[\\/]auth\.ts$/ }, () => ({
      contents: authStub,
      loader: "ts",
    }));
  },
};

// The same start as main.tsx, without sign-in, rendering into the frame's root and query cache.
const entry = join(source, ".madar-preview-entry.tsx");
writeFileSync(
  entry,
  `import "./styles/tokens.css";
import "./styles/app.css";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createRoot } from "react-dom/client";
import { App } from "./app/App";
window.madarRoot ??= createRoot(document.getElementById("root"));
window.madarQueries ??= new QueryClient();
window.madarRoot.render(<QueryClientProvider client={window.madarQueries}><App /></QueryClientProvider>);
`,
);

try {
  const screens = await Bun.build({
    entrypoints: [entry],
    format: "iife",
    target: "browser",
    minify: true,
    define: { "process.env.NODE_ENV": '"production"' },
    plugins: [preview],
  });
  if (!screens.success) {
    throw new AggregateError(screens.logs, "The screens could not be built.");
  }

  const js = await screens.outputs.find((output) => output.path.endsWith(".js"))?.text();
  const css = (await screens.outputs.find((output) => output.path.endsWith(".css"))?.text()) ?? "";
  if (!js) {
    throw new Error("The screens build produced no script.");
  }

  // The styles travel inside the script, marked so that the frame can replace them with a newer version's.
  const bundle = `(()=>{const s=document.createElement("style");s.dataset.madar="saved";s.textContent=${JSON.stringify(css)};document.head.append(s);})();\n${js}`;
  mkdirSync(artifactFolder, { recursive: true });
  writeFileSync(join(artifactFolder, "screens.js"), bundle);

  // For the picture: React and a temporary API for the screens, as Madar's frame gives them.
  const host = await Bun.build({
    entrypoints: [join(import.meta.dir, "host.ts")],
    format: "iife",
    target: "browser",
    minify: true,
    define: { "process.env.NODE_ENV": '"production"' },
  });
  if (!host.success) {
    throw new AggregateError(host.logs, "The picture page could not be built.");
  }

  mkdirSync(pictureFolder, { recursive: true });
  writeFileSync(join(pictureFolder, "host.js"), await host.outputs[0].text());
  writeFileSync(join(pictureFolder, "screens.js"), bundle);
  writeFileSync(
    join(pictureFolder, "index.html"),
    `<!doctype html><html lang="en"><head><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><title>Preview</title></head><body><div id="root"></div><script src="host.js"></script><script src="screens.js"></script></body></html>`,
  );
} finally {
  rmSync(entry, { force: true });
}
