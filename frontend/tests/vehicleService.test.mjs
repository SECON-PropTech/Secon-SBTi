import assert from "node:assert/strict";
import { test } from "node:test";
import { createVehicle, getVehicles } from "../src/Services/vehicleService.ts";
import { NO_PERMISSION_MESSAGE } from "../src/utils/noPermission.ts";

test("fetches the registered vehicles", async (t) => {
    const vehicles = [
        { registrationNumber: "ABC123", vehicleType: "Bil" },
        { registrationNumber: "DEF456", vehicleType: null },
    ];
    t.mock.method(globalThis, "fetch", async () => Response.json(vehicles));

    assert.deepEqual(await getVehicles(), vehicles);
});

test("sends the new vehicle and returns it as the backend saved it", async (t) => {
    const fetch = t.mock.method(globalThis, "fetch", async () =>
        Response.json({ registrationNumber: "ABC123", vehicleType: "Bil" }, { status: 201 })
    );

    const saved = await createVehicle({ registrationNumber: "abc 123", vehicleType: "Bil" });

    const [url, init] = fetch.mock.calls[0].arguments;
    assert.equal(url, "/api/vehicles");
    assert.equal(init.method, "POST");
    assert.equal(init.headers["Content-Type"], "application/json");
    assert.deepEqual(JSON.parse(init.body), { registrationNumber: "abc 123", vehicleType: "Bil" });
    assert.deepEqual(saved, { registrationNumber: "ABC123", vehicleType: "Bil" });
});

test("a duplicate shows the message from the backend", async (t) => {
    t.mock.method(globalThis, "fetch", async () =>
        Response.json(
            { errors: { registrationNumber: ["Registreringsnumret är redan registrerat."] } },
            { status: 400 }
        )
    );

    await assert.rejects(createVehicle({ registrationNumber: "ABC123", vehicleType: null }), {
        message: "Registreringsnumret är redan registrerat.",
    });
});

test("a 400 without readable errors keeps the general message", async (t) => {
    t.mock.method(globalThis, "fetch", async () => new Response("<html>", { status: 400 }));

    await assert.rejects(createVehicle({ registrationNumber: "ABC123", vehicleType: null }), {
        message: "Kunde inte spara. Kontrollera värdena.",
    });
});

const requests = [
    ["fetching", () => getVehicles(), "Kunde inte hämta fordon (500)"],
    ["saving", () => createVehicle({ registrationNumber: "ABC123", vehicleType: null }), "Kunde inte spara fordonet (500)"],
];

for (const [name, request, serverError] of requests) {
    const cases = [
        [401, "Du är inte inloggad. Logga in igen."],
        [403, NO_PERMISSION_MESSAGE],
        [500, serverError],
    ];

    for (const [status, message] of cases) {
        test(`${name}: ${status} explains what went wrong`, async (t) => {
            t.mock.method(globalThis, "fetch", async () => new Response(null, { status }));

            await assert.rejects(request, { message });
        });
    }

    test(`${name}: no contact with the server is explained`, async (t) => {
        t.mock.method(globalThis, "fetch", async () => {
            throw new TypeError("fetch failed");
        });

        await assert.rejects(request, {
            message: "Kunde inte nå servern. Kontrollera anslutningen och försök igen.",
        });
    });
}
