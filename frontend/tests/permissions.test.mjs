import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";
import { ADMIN_ROLE, REPORTER_ROLE, definitionFor } from "../src/utils/permissions.ts";

// Read from the backend, so a new permission there can't be forgotten here.
const enumFile = readFileSync(new URL("../../backend/Authorization/Permission.cs", import.meta.url), "utf8");
const backendPermissions = [...enumFile.matchAll(/^\s+(\w+),\s*$/gm)].map((match) => match[1]);

test("Administratör has every permission in the backend", () => {
    assert.deepEqual(definitionFor(ADMIN_ROLE).permissions.toSorted(), backendPermissions.toSorted());
});

test("Rapportör can read and register vehicles", () => {
    const { permissions } = definitionFor(REPORTER_ROLE);

    assert.ok(permissions.includes("ReadVehicles"));
    assert.ok(permissions.includes("WriteVehicles"));
});
