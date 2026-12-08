import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";

const css = readFileSync(new URL("./styles.css", import.meta.url), "utf8");

/** All declarations of every rule whose selector list is exactly `selector`. */
function declarations(selector: string): Map<string, string> {
  const found = new Map<string, string>();
  const rule = /([^{}]+)\{([^{}]*)\}/g;
  for (const match of css.matchAll(rule)) {
    const selectors = match[1].replace(/\/\*[\s\S]*?\*\//g, "").split(",").map((part) => part.trim());
    if (!selectors.includes(selector)) continue;
    for (const line of match[2].split(";")) {
      const [name, ...value] = line.split(":");
      if (name?.trim() && value.length) found.set(name.trim(), value.join(":").trim());
    }
  }
  return found;
}

describe("assessment answer options", () => {
  it("has a picked style", () => {
    expect(declarations(".sit2-opt.picked").get("background")).toBeTruthy();
  });

  it("does not make a hovered option look picked", () => {
    const hover = declarations(".sit2-opt:hover");
    const picked = declarations(".sit2-opt.picked");
    const resting = declarations(".sit2-opt");
    const hoverFill = hover.get("background") ?? hover.get("background-color") ?? resting.get("background");
    expect(hoverFill).not.toBe(picked.get("background"));
  });
});
