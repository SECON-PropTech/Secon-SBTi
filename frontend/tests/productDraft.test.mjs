import assert from "node:assert/strict";
import { test } from "node:test";
import {
    createDraft,
    draftToRequest,
} from "../src/utils/productDraft.ts";

const originalGroup = "00000000-0000-0000-0000-000000000001";
const otherGroup = "00000000-0000-0000-0000-000000000002";

const product = {
    groupId: originalGroup,
    kwhPerYear: 50,
    lifetimeYears: 10,
    measurementQuality: "measured",
    comment: null,
};

test("an energy-only edit preserves the original group intent", () => {
    const draft = createDraft(product);
    const request = draftToRequest({
        ...draft,
        kwhPerYear: "75",
    });

    assert.equal(request.updateGroup, false);
    assert.equal(request.kwhPerYear, 75);
});

const cases = [
    ["changing the group", originalGroup, otherGroup, true],
    ["clearing the group", originalGroup, null, true],
    ["assigning the first group", null, otherGroup, true],
    ["keeping the original group", originalGroup, originalGroup, false],
];

for (const [name, initialGroup, selectedGroup, expectedUpdate] of cases) {
    test(name, () => {
        const draft = createDraft({
            ...product,
            groupId: initialGroup,
        });

        const request = draftToRequest({
            ...draft,
            groupId: selectedGroup,
        });

        assert.equal(request.updateGroup, expectedUpdate);
        assert.equal(request.groupId, selectedGroup);
    });
}