import assert from "node:assert/strict";
import { test } from "node:test";
import {
    getSoldProducts,
    getAllProductMaterials,
    getProductPeriod,
    updateProductPeriodEntry,
} from "../src/Services/soldProductsService.ts";
import { NO_PERMISSION_MESSAGE } from "../src/utils/noPermission.ts";

const productId = "00000000-0000-0000-0000-000000000312";
const entryId = "00000000-0000-0000-0000-000000000001";

const cases = [
    [
        "products",
        () => getSoldProducts(),
        "Kunde inte hämta produkter",
    ],
    [
        "product materials",
        () => getAllProductMaterials(),
        "Kunde inte hämta produktmaterial",
    ],
    [
        "period entries",
        () => getProductPeriod(productId, 2026),
        "Kunde inte hämta produktens periodposter",
    ],
    [
        "saving a period entry",
        () => updateProductPeriodEntry(productId, entryId, {
            quantity: 1,
            date: "2026-01-01",
            measurementQuality: "estimated",
            comment: null,
        }),
        "Kunde inte uppdatera periodregistreringen",
    ],
];

for (const [name, request, fallback] of cases) {
    test(`${name}: 403 explains the missing permission`, async (t) => {
        t.mock.method(globalThis, "fetch", async () =>
            new Response(null, { status: 403 })
        );

        await assert.rejects(request, {
            message: NO_PERMISSION_MESSAGE,
        });
    });

    test(`${name}: server errors keep their normal message`, async (t) => {
        t.mock.method(globalThis, "fetch", async () =>
            new Response(null, { status: 500 })
        );

        await assert.rejects(request, {
            message: fallback,
        });
    });
}