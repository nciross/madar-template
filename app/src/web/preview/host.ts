// The page behind the app's picture: what Madar's preview frame gives the screens. React and React
// Query, and a temporary API in memory that starts empty, so the first screen shows as a new user sees it.
import * as query from "@tanstack/react-query";
import * as react from "react";
import * as jsx from "react/jsx-runtime";
import * as reactDom from "react-dom";
import * as client from "react-dom/client";

const store = new Map<string, unknown[]>();

const answer = (status: number, body?: unknown) =>
  new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });

Object.assign(window, {
  madarVendor: {
    react,
    "react-dom": reactDom,
    "react-dom/client": client,
    "react/jsx-runtime": jsx,
    "@tanstack/react-query": query,
  },
  fetch: async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = new URL(
      String(input instanceof Request ? input.url : input),
      "https://preview.invalid",
    );
    const method = (init?.method ?? "GET").toUpperCase();
    const items = store.get(url.pathname) ?? [];
    if (method === "GET") {
      return answer(200, items);
    }
    if (method === "POST") {
      const item = {
        id: crypto.randomUUID(),
        ...(JSON.parse(String(init?.body ?? "{}")) as object),
      };
      store.set(url.pathname, [item, ...items]);
      return answer(201, item);
    }
    return answer(204);
  },
});
