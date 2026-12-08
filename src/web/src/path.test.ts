import { afterEach, describe, expect, it, vi } from "vitest";
import { openPath } from "./api";

function answer(status: number, body: unknown) {
  vi.stubGlobal("fetch", vi.fn(async () => new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } })));
}

afterEach(() => vi.unstubAllGlobals());

describe("openPath", () => {
  it("reads 'no result yet' as a state, not an error", async () => {
    answer(409, { title: "Path not ready", detail: "Finish your assessment first." });
    await expect(openPath()).resolves.toBeNull();
  });

  it("still reports a real refusal as an error, with the server's reason", async () => {
    answer(400, { title: "Path refused", detail: "The core API refused this path command." });
    await expect(openPath()).rejects.toThrow("The core API refused this path command.");
  });

  it("returns the path with an empty step list when the server sends none", async () => {
    answer(200, { pathId: "p1", resultId: "r1", benchmarkVersionId: "b1" });
    const path = await openPath();
    expect(path?.steps).toEqual([]);
  });
});
