// One vehicle, both when it is sent to and read from the backend. Null vehicle type means "not set".
export type Vehicle = {
    registrationNumber: string;
    vehicleType: string | null;
};
