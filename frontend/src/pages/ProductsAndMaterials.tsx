import { NavLink } from "react-router-dom";
import ProductGroupsTab from "../components/ProductsAndMaterials/ProductGroupsTab";
import MaterialsTab from "../components/ProductsAndMaterials/MaterialsTab";
import { usePermissions } from "../hooks/usePermissions";
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission";
import { paths } from "../utils/paths";
import "../components/Scope311/EnergyConsumption.css";
import "../components/Users/Users.css";
import "../components/ProductsAndMaterials/ProductsAndMaterials.css";

type Props = {
    tab: "groups" | "materials";
};

// Product groups, materials and treatments. Each tab has its own address, see App.tsx
function ProductsAndMaterials({ tab }: Props) {
    const { can, isLoading } = usePermissions();
    const canManageGroups = can("ManageProductGroups");
    const canManageMaterials = can("ManageMaterials");
    const canOpenTab = tab === "groups" ? canManageGroups : canManageMaterials;

    // Decides what to show under the tabs
    let content;
    if (isLoading) {
        content = <p className="text-secondary mt-4">Hämtar data ..</p>;
    } else if (!canOpenTab) {
        content = <div className="alert alert-danger" role="alert">{NO_PERMISSION_MESSAGE}</div>;
    } else if (tab === "groups") {
        content = <ProductGroupsTab/>;
    } else {
        content = <MaterialsTab/>;
    }

    return (
        
        <div className="energy-page">
            <h1 className="fs-2 my-1">Produkt- och materialhantering</h1>
            <p className="text-secondary mb-0">Hantera produktgrupper, material och behandlingar.</p>

            {/* No tabs for a user who can't open any of them */}
            {(canManageGroups || canManageMaterials) && (
                <nav className="products-tabs" aria-label="Produkt- och materialhantering">
                    <NavLink to={paths["product-groups"]} end className="products-tab">Produktgrupper</NavLink>
                    <NavLink to={paths["materials"]} className="products-tab">Materialhantering</NavLink>
                </nav>
            )}

            {content}
        </div>
    );
}


export default ProductsAndMaterials;

