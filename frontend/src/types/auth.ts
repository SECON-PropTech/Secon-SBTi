import type { Permission } from "./role"
export interface LoginUser {
    id: string;
    firstName: string;
    lastName: string;
    email: string | null;
}

export interface CurrentUser {
    id: string;
    name: string | null;
    email: string | null;
    roles: string[];
    permissions: Permission[];
}

export interface ApiError {
    message: string;
}
