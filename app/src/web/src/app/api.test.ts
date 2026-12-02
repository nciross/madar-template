import { afterEach, expect, mock, test } from "bun:test";
import { ApiError, request } from "./api";

const realFetch = globalThis.fetch;
const token = () => Promise.resolve("token");

afterEach(() => {
  globalThis.fetch = realFetch;
});

function respondWith(status: number, body: unknown) {
  const fake = mock((_path: string, _init: RequestInit) =>
    Promise.resolve(Response.json(body, { status })),
  );
  globalThis.fetch = fake as unknown as typeof fetch;
  return fake;
}

test("sends the access token", async () => {
  const fake = respondWith(200, []);
  await request("/api/notes", token);
  expect(fake.mock.calls[0]?.[1].headers).toMatchObject({ Authorization: "Bearer token" });
});

test("shows the first validation message", async () => {
  respondWith(400, { title: "Invalid", errors: { Text: ["Text is too long."] } });
  const error: unknown = await request("/api/notes", token).catch((caught) => caught);
  expect(error).toBeInstanceOf(ApiError);
  expect((error as ApiError).message).toBe("Text is too long.");
});
