import test from "node:test";
import assert from "node:assert/strict";
import { copyCeiling, warOrganUnitName } from "./mfm_ranges.mjs";

test("finite exclusive ranges convert to inclusive ceilings", () => {
  assert.equal(copyCeiling("[1,3)"), 2);
  assert.equal(copyCeiling("[3,5)"), 4);
});
test("finite inclusive ranges retain their upper bound", () => {
  assert.equal(copyCeiling("[1,2]"), 2);
  assert.equal(copyCeiling("[3,5]"), 5);
});
test("open-ended ranges use their lower bound except universal tier", () => {
  assert.equal(copyCeiling("[3,)"), 3);
  assert.equal(copyCeiling("[4,)"), 4);
  assert.equal(copyCeiling("[1,)"), null);
});
test("empty, reversed, and malformed ranges are rejected", () => {
  assert.throws(() => copyCeiling("[3,3)"), /invalid range/);
  assert.throws(() => copyCeiling("[5,3]"), /invalid range/);
  assert.throws(() => copyCeiling("[1,2"), /unsupported/);
});

test("explicit MFM aliases map to exact WarOrgan display names", () => {
  assert.equal(warOrganUnitName("Death Guard", "Myphitic Blight-Haulers"), "Myphitic Blight-hauler");
  assert.equal(warOrganUnitName("Orks", "Myphitic Blight-Haulers"), "Myphitic Blight-Haulers");
});
