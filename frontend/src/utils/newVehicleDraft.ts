// Same list as CreateVehicleRequest in the backend
export const vehicleTypes = ["Bil", "Skåpbil", "Buss", "Lastbil", "Grävmaskin"];

// The backend only keeps letters and digits, so a lone "-" is a missing number too.
export function findRegistrationNumberError(registrationNumber: string): string | null {
    return /[\p{L}\p{Nd}]/u.test(registrationNumber) ? null : "Ange ett registreringsnummer.";
}
