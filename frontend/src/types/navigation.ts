// The pages that can be opened in the app.
//  a PageId can only be one of these strings.

// To add a new page:
// 1. Add its id here eg: | "scope-1"
// 2. Add its address in utils/paths.ts
// 3. Add a <Route> for it in App.tsx
// 4. Add a menu item in components/Layout/Sidebar.tsx (if it should be shown in the menu)
export type PageId = 
    "scope-3.1" 
    | "scope-3.11" 
    | "scope-3.12" 
    | "imports" 
    | "visma-goods" 
    | "visma-services"
    | "mobigo" 
    | "history"
    | "users"
    | "product-groups"
    | "materials"
    | "exports"
    | "atmoz-export"
    | "atmoz-scope312-export"
    | "service-accounts"
    | "vehicles";
