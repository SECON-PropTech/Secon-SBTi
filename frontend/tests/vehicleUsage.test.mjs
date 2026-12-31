import assert from "node:assert/strict";
import { test } from "node:test";
import {
    changeFuelType, createNewUsageDraft, createUsageDraft, findUsageErrors, totalPerUnit, usageDraftToRequest,
} from "../src/utils/vehicleUsage.ts";

const diesel = {
    id: "row-1", registrationNumber: "ABC123", fuelType: "Diesel", energyOrigin: null, date: "2026-03-01", value: 40.5,
    unit: "liter", measurementQuality: "measured", comment: null, sourceSystem: "okq8",
};
const electricity = {
    ...diesel, id: "row-2", fuelType: "El", energyOrigin: "Vindkraft", value: 310, unit: "kWh", sourceSystem: null,
};

test("litres and kWh get one total each and are never added together", () => {
    const petrol = { ...diesel, fuelType: "Bensin", value: 10, sourceSystem: null };

    assert.deepEqual(totalPerUnit([electricity, diesel, petrol, diesel]), [
        { unit: "liter", total: 91, fuels: ["Diesel", "Bensin"], sources: ["OKQ8", "Manuell"] },
        { unit: "kWh", total: 310, fuels: ["El"], sources: ["Manuell"] },
    ]);
});

test("a vehicle with 0 litres has a total, a vehicle without rows has none", () => {
    assert.deepEqual(totalPerUnit([{ ...diesel, value: 0 }]),
        [{ unit: "liter", total: 0, fuels: ["Diesel"], sources: ["OKQ8"] }]);
    assert.deepEqual(totalPerUnit([]), []);
});

const validDraft = createUsageDraft(diesel);

test("a saved row can be opened and saved again without changing", () => {
    for (const row of [diesel, electricity, { ...diesel, comment: "60 % av 100 liter", value: 0 }]) {
        const { id, ...request } = row;

        assert.deepEqual(usageDraftToRequest(createUsageDraft(row), "ABC123"), request, id);
    }
});

test("the amount is shown and read with a decimal comma", () => {
    assert.equal(validDraft.value, "40,5");
    assert.equal(usageDraftToRequest({ ...validDraft, value: "12,75" }, "ABC123").value, 12.75);
});

test("an empty comment is saved as no comment", () => {
    assert.equal(usageDraftToRequest({ ...validDraft, comment: "  " }, "ABC123").comment, null);
});

test("0 is a valid amount but an empty field is not", () => {
    assert.deepEqual(findUsageErrors({ ...validDraft, value: "0" }), {});
    assert.deepEqual(findUsageErrors({ ...validDraft, value: " " }), { value: "Ange en mängd som är 0 eller mer." });
});

for (const [field, value, message] of [
    ["value", "-1", "Ange en mängd som är 0 eller mer."],
    ["value", "abc", "Ange en mängd som är 0 eller mer."],
    ["value", "1000000001", "Högst 1 000 000 000."],
    ["fuelType", "", "Välj ett drivmedel."],
    ["date", "", "Välj ett datum."],
    ["date", "1999-12-31", "Välj ett datum mellan år 2000 och 2100."],
    ["comment", "a".repeat(2001), "Högst 2 000 tecken."],
]) {
    test(`${field} "${value.slice(0, 12)}" is stopped before it is sent`, () => {
        assert.deepEqual(findUsageErrors({ ...validDraft, [field]: value }), { [field]: message });
    });
}

test("a new row has no fuel or amount, so neither can be saved by mistake", () => {
    const draft = createNewUsageDraft(2020);

    assert.equal(draft.date, "2020-01-01");
    assert.deepEqual(Object.keys(findUsageErrors(draft)).sort(), ["fuelType", "value"]);
});

test("changing between litres and kWh empties the amount", () => {
    assert.equal(changeFuelType(validDraft, "El").value, "");
    assert.equal(changeFuelType(createUsageDraft(electricity), "Diesel").value, "");
    assert.equal(changeFuelType(validDraft, "HVO").value, "40,5");
});

test("choosing the first fuel keeps an amount that is already typed", () => {
    assert.equal(changeFuelType({ ...createNewUsageDraft(2020), value: "12" }, "El").value, "12");
});

test("only electricity is sent with an origin and in kWh", () => {
    const fromElectricity = { ...changeFuelType(createUsageDraft(electricity), "Diesel"), value: "5" };
    const toElectricity = { ...changeFuelType(validDraft, "El"), value: "5" };

    const litres = usageDraftToRequest(fromElectricity, "ABC123");
    assert.equal(litres.unit, "liter");
    assert.equal(litres.energyOrigin, null);

    const kwh = usageDraftToRequest(toElectricity, "ABC123");
    assert.equal(kwh.unit, "kWh");
    assert.equal(kwh.energyOrigin, "Ospecificerat");
});
