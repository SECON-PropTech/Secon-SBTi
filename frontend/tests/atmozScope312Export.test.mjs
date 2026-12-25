import assert from "node:assert/strict";
import { test } from "node:test";
import {
    toAtmozScope312Tsv,
} from "../src/utils/atmozScope312Clipboard.ts";
import {
    getAtmozScope312Export,
} from "../src/Services/atmozScope312ExportService.ts";

function row(overrides = {}) {
    return {
        orgLevel1: "Secon",
        orgLevel2: null,
        orgLevel3: null,
        country: null,
        productType: "Pump",
        wasteType: "Plast",
        wasteTreatment: "Materialåtervinning",
        weightKg: 0.1234,
        measuredOrEstimated: "Uppskattat",
        comment: "Kommentar",
        ...overrides,
    };
}

test("copies exactly columns B–K in the template order", () => {
    const cells = toAtmozScope312Tsv([row()], ",").split("\t");

    assert.deepEqual(cells, [
        "Secon",
        "",
        "",
        "",
        "Pump",
        "Plast",
        "Materialåtervinning",
        "0,1234",
        "Uppskattat",
        "Kommentar",
    ]);
});

test("supports a decimal point without rounding weight to two decimals", () => {
    const cells = toAtmozScope312Tsv([row()], ".").split("\t");

    assert.equal(cells[7], "0.1234");
});

test("keeps comments in one cell and prevents Excel formulas", () => {
    const cells = toAtmozScope312Tsv(
        [row({
            productType: "=1+1",
            comment: "+test\tandra raden\nslut",
        })],
        ","
    ).split("\t");

    assert.equal(cells.length, 10);
    assert.equal(cells[4], "'=1+1");
    assert.equal(cells[9], "'+test andra raden slut");
});

for (const [status, message] of [
    [401, "Du behöver vara inloggad för att exportera."],
    [403, "Du saknar behörighet att exportera Scope 3.12."],
    [500, "Kunde inte hämta exportunderlaget. Försök igen."],
]) {
    test(`export request handles HTTP ${status}`, async (t) => {
        t.mock.method(globalThis, "fetch", async () =>
            new Response(null, { status })
        );

        await assert.rejects(
            () => getAtmozScope312Export(
                2026,
                new AbortController().signal
            ),
            { message }
        );
    });
}

test("requests the selected year with authentication credentials", async (t) => {
    const expected = {
        year: 2026,
        rows: [],
        productsWithoutMaterials: [],
        totalWeightKg: 0,
    };

    const signal = new AbortController().signal;

    t.mock.method(globalThis, "fetch", async (url, options) => {
        assert.equal(
            url,
            "/api/scope312/atmoz-export/products?year=2026"
        );
        assert.equal(options.credentials, "include");
        assert.equal(options.signal, signal);

        return new Response(JSON.stringify(expected), {
            status: 200,
            headers: { "Content-Type": "application/json" },
        });
    });

    assert.deepEqual(
        await getAtmozScope312Export(2026, signal),
        expected
    );
});