import assert from "node:assert/strict";
import { test } from "node:test";
import { importMobigo } from "../src/Services/mobigoImportService.ts";

test("shows the import failure detail returned by the API", async (t) => {
    const detail = "Förhandsgranska filen igen innan du försöker importera på nytt.";
    t.mock.method(globalThis, "fetch", async () => Response.json({ detail }, { status: 500 }));

    const result = await importMobigo(new File(["test"], "test.xlsx"));

    assert.deepEqual(result, { kind: "error", message: detail });
});

test("shows a useful fallback when a server failure returns HTML", async (t) => {
    t.mock.method(globalThis, "fetch", async () => new Response("<html>Error</html>", { status: 502 }));

    const result = await importMobigo(new File(["test"], "test.xlsx"));

    assert.equal(result.kind, "error");
    assert.match(result.message, /Förhandsgranska filen igen/);
    assert.doesNotMatch(result.message, /<html>/);
});

for (const detail of [{ database: "internal" }, "", "   ", 42]) {
    test(`uses the fallback for an invalid problem detail: ${JSON.stringify(detail)}`, async (t) => {
        t.mock.method(globalThis, "fetch", async () => Response.json({ detail }, { status: 500 }));
        const result = await importMobigo(new File(["test"], "test.xlsx"));
        assert.equal(result.kind, "error");
        assert.equal(typeof result.message, "string");
        assert.match(result.message, /Förhandsgranska filen igen/);
    });
}

for (const status of [201, 409, 422]) {
    test(`returns a recoverable error when the ${status} response body is interrupted`, async (t) => {
        t.mock.method(globalThis, "fetch", async () => new Response('{"fileName":', { status }));
        const result = await importMobigo(new File(["test"], "test.xlsx"));
        assert.equal(result.kind, "error");
        assert.match(result.message, /Förhandsgranska filen igen/);
    });
}

test("asks for a preview if the connection is lost before the result is known", async (t) => {
    t.mock.method(globalThis, "fetch", async () => { throw new TypeError("Failed to fetch"); });
    const result = await importMobigo(new File(["test"], "test.xlsx"));
    assert.equal(result.kind, "error");
    assert.match(result.message, /Förhandsgranska filen igen/);
});

for (const status of [201, 409, 422]) {
    test(`preserves a complete ${status} import result`, async (t) => {
        const data = {
            fileName: "test.xlsx", deliveryDateFrom: "2026-01-10", deliveryDateTo: "2026-01-11",
            total: 300, fileTotal: 300, canImport: status === 201,
            blockers: status === 201 ? [] : ["FileAlreadyImported"], warnings: [], issues: [],
            previousImport: null, toImport: { lines: 2, rows: 2, quantity: 3 },
            alreadyImported: { lines: 0, rows: 0, quantity: 0 },
            linesToImport: [], changedLines: [], newProducts: [], skippedRows: [],
            importBatchId: status === 201 ? "00000000-0000-0000-0000-000000000041" : null,
        };
        t.mock.method(globalThis, "fetch", async () => Response.json(data, { status }));
        const result = await importMobigo(new File(["test"], "test.xlsx"));
        assert.deepEqual(result, { kind: status === 201 ? "ok" : "blocked", data });
    });
}
