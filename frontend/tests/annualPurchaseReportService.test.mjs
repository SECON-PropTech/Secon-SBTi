import assert from "node:assert/strict";
import { test } from "node:test";
import { getAnnualPurchaseReport } from "../src/Services/annualPurchaseReportService.ts";

test("requests the selected calendar year with authentication and cancellation", async (t) => {
    const report = { year: 2024, periodFrom: "2024-01-01", periodTo: "2024-12-31", goods: [], services: { unit: "sek", value: 0, count: 0 } };
    const controller = new AbortController();
    t.mock.method(globalThis, "fetch", async (url, options) => {
        assert.equal(url, "/api/scope31/annual-report?year=2024");
        assert.equal(options.credentials, "include");
        assert.equal(options.signal, controller.signal);
        return Response.json(report);
    });
    assert.deepEqual(await getAnnualPurchaseReport("2024", controller.signal), report);
});

for (const status of [401, 403, 500]) {
    test(`a failed report (${status}) is an error, never an empty year's totals`, async (t) => {
        t.mock.method(globalThis, "fetch", async () => new Response(null, { status }));
        await assert.rejects(getAnnualPurchaseReport("2024", new AbortController().signal), /årsrapport|inloggad|behörighet/);
    });
}
