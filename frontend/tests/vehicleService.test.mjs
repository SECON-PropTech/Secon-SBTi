import assert from "node:assert/strict";
import { test } from "node:test";
import {
    createVehicle, createVehicleUsage, deleteVehicleUsage, getVehicles, getVehicleUsage, updateVehicleType, updateVehicleUsage,
} from "../src/Services/vehicleService.ts";
import { NO_PERMISSION_MESSAGE } from "../src/utils/noPermission.ts";

const fuel = {
    registrationNumber: "ABC123", fuelType: "Diesel", energyOrigin: null, date: "2026-03-01", value: 0,
    unit: "liter", measurementQuality: "measured", comment: null, sourceSystem: "okq8",
};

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

test("fetches the fuel for the chosen year", async (t) => {
    const fetch = t.mock.method(globalThis, "fetch", async () => Response.json([{ id: "row-1", ...fuel }]));

    assert.deepEqual(await getVehicleUsage(2026), [{ id: "row-1", ...fuel }]);
    assert.equal(fetch.mock.calls[0].arguments[0], "/api/vehicle-usage?year=2026");
});

const writes = [
    ["adding fuel", () => createVehicleUsage(fuel), "POST", "/api/vehicle-usage", fuel],
    ["changing fuel", () => updateVehicleUsage("row-1", fuel), "PUT", "/api/vehicle-usage/row-1", fuel],
    ["removing fuel", () => deleteVehicleUsage("row-1"), "DELETE", "/api/vehicle-usage/row-1", undefined],
    ["changing the type", () => updateVehicleType("ÅÄÖ123", "Buss"), "PUT", "/api/vehicles/%C3%85%C3%84%C3%96123/type", { vehicleType: "Buss" }],
    ["clearing the type", () => updateVehicleType("ABC123", null), "PUT", "/api/vehicles/ABC123/type", { vehicleType: null }],
];

for (const [name, request, method, url, body] of writes) {
    test(`${name} sends the right request`, async (t) => {
        const fetch = t.mock.method(globalThis, "fetch", async () => new Response(null, { status: 204 }));

        await request();

        const [sentUrl, init] = fetch.mock.calls[0].arguments;
        assert.equal(sentUrl, url);
        assert.equal(init.method, method);
        assert.equal(init.credentials, "include");
        assert.deepEqual(init.body && JSON.parse(init.body), body);
    });
}

test("refused fuel shows the message from the backend", async (t) => {
    t.mock.method(globalThis, "fetch", async () =>
        Response.json({ errors: { comment: ["Kommentaren får vara högst 2 000 tecken."] } }, { status: 400 })
    );

    await assert.rejects(createVehicleUsage(fuel), { message: "Kommentaren får vara högst 2 000 tecken." });
});

for (const [name, request] of writes.slice(1, 3)) {
    test(`${name} that someone else has removed is explained`, async (t) => {
        t.mock.method(globalThis, "fetch", async () => new Response(null, { status: 404 }));

        await assert.rejects(request, { message: "Raden finns inte längre. Ladda om sidan." });
    });
}

const requests = [
    ["fetching fuel", () => getVehicleUsage(2026), "Kunde inte hämta drivmedel (500)"],
    ["adding fuel", () => createVehicleUsage(fuel), "Kunde inte spara drivmedlet (500)"],
    ["changing fuel", () => updateVehicleUsage("row-1", fuel), "Kunde inte spara drivmedlet (500)"],
    ["removing fuel", () => deleteVehicleUsage("row-1"), "Kunde inte ta bort drivmedlet (500)"],
    ["changing the type", () => updateVehicleType("ABC123", "Bil"), "Kunde inte spara fordonstypen (500)"],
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
