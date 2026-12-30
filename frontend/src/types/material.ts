//a material and its end-of-life treatment. Every material has exactly one.
export type Material = {
    id: string;
    name: string;
    treatmentId: string;
    treatmentName: string;
}

// An end-of-life treatment, shared by all materials
export type Treatment = {
    id: string;
    name: string;
};
