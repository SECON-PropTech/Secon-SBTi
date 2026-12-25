import assert from "node:assert/strict";
import { test } from "node:test";
import { findRegistrationNumberError } from "../src/utils/newVehicleDraft.ts";

for (const number of ["ABC123", "abc 12d", "ABC-123", "Å1", "ABCDEF"]) {
    test(`"${number}" is accepted`, () => {
        assert.equal(findRegistrationNumberError(number), null);
    });
}

const missing = [
    ["an empty field", ""],
    ["only spaces", "   "],
    ["only a dash", " - "],
    ["only an invisible character", "\u200b"],
];

for (const [name, number] of missing) {
    test(`${name} counts as a missing number`, () => {
        assert.equal(findRegistrationNumberError(number), "Ange ett registreringsnummer.");
    });
}
