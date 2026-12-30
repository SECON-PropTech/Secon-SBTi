import { useState } from "react";
import { NavLink, useLocation, useNavigate } from "react-router-dom";
import { createPortal } from "react-dom";
import type { PageId } from "../../types/navigation";
import { paths } from "../../utils/paths";
import { logout } from "../../Services/authService";
import seconLogo from "../../assets/secon_logo.svg";
import { House, UsersRound, Download, Layers } from "lucide-react";
import "./Sidebar.css";

//One menu item: which page it opens, 
// the scope number and the full name

type MenuItem = {
    id: PageId;
    number: string;
    label: string;
};

const menuItems: MenuItem[] = [
    {id: "scope-3.1", number: "3.1", label: "Köpta varor och tjänster"},
    {id: "scope-3.11", number: "3.11", label: "Användning av sålda produkter"},
    {id: "scope-3.12", number: "3.12", label: "Slutbehandling av sålda produkter"},
]

// NavLink adds the class "active" by itself when its page is open
function Sidebar(){
    const { pathname } = useLocation();
    const navigate = useNavigate();

    const [isLoggingOut, setIsLoggingOut] = useState(false);
    const [logoutError, setLogoutError] = useState("");

    // Controls the visibility of the logout confirmation modal
    const [showLogoutModal, setShowLogoutModal] = useState<boolean>(false);

    // Logs out the user and redirects to the login page
    async function handleLogout() {
        setIsLoggingOut(true);
        setLogoutError("");

        try {
            await logout();
            navigate("/login", {replace: true, state: { loggedOut: true }});
        } catch (error) {
            setLogoutError(
                error instanceof Error
                    ? error.message
                    : "Något gick fel vid utloggningen."
            );
        } finally {
            setIsLoggingOut(false);
        }
    }
    return (
        <aside className="sidebar">
            <img src={seconLogo} alt="SECON" className="sidebar-logo"/>

            <NavLink to={paths["imports"]} className="sidebar-link sidebar-home">
                <House size={20} className="sidebar-home-icon"/>
                <span>Startsida</span>
            </NavLink>

            {/* Shown to everyone; the page says so if the user lacks the permission */}
            <NavLink to={paths["users"]} className="sidebar-link sidebar-users">
                <UsersRound size={20} className="sidebar-icon"/>
                <span>Användare</span>
            </NavLink>

            {/* Active on both tabs, their addresses start the same way */}
            <NavLink to={paths["product-groups"]} className="sidebar-link sidebar-products">
                <Layers size={20} className="sidebar-icon"/>
                <span>Produkt- och materialhantering</span>
            </NavLink>

            <p className="sidebar-heading">Scopes</p>

            <nav className="sidebar-nav">
              {menuItems.map((item) => (

                <NavLink key={item.id} to={paths[item.id]} replace={pathname === paths[item.id]} className="sidebar-link">
                    <span className="sidebar-number">{item.number}</span>
                    <span>{item.label}</span>
                </NavLink>
            ))}
            </nav>


            {/* Stays highlighted on the export pages opened from the hub */}
            <NavLink to={paths["exports"]} className="sidebar-link sidebar-exports">
                <Download size={20} className="sidebar-icon"/>
                <span>Exporter</span>
            </NavLink>

            <NavLink to={paths["service-accounts"]} className="sidebar-link">
                <span>Tjänstekonton</span>
            </NavLink>

            <NavLink to={paths["vehicles"]} className="sidebar-link">
                <span>Fordon</span>
            </NavLink>

            <div className="sidebar-bottom">
                <button
                    type="button"
                    className="sidebar-logout"
                    onClick={() => {setLogoutError("");
                    setShowLogoutModal(true);
}}
                    disabled={isLoggingOut}
                >
                    <span aria-hidden="true">↪</span>
                    {isLoggingOut ? "Loggar ut..." : "Logga ut"}
                </button>

                <p className="sidebar-footer">SBTi-rapportering</p>
            </div>

            {/* Logout confirmation modal */}
            {showLogoutModal && createPortal(
                <div className="logout-modal-overlay">
                    <div
                        className="logout-modal"
                        role="dialog"
                        aria-modal="true"
                        aria-labelledby="logout-modal-title"
                    >
                        <h5 id="logout-modal-title">Logga ut</h5>

                        <p>Är du säker på att du vill logga ut?</p>

                        {logoutError && (<p className="sidebar-error" role="alert">{logoutError}</p>)}

                        <div className="logout-modal-actions">
                            <button
                                type="button"
                                className="btn btn-outline-secondary"
                                onClick={() => setShowLogoutModal(false)}
                                disabled={isLoggingOut}
                            >
                                Avbryt
                            </button>

                            <button
                                type="button"
                                className="btn logout-modal-confirm"
                                onClick={handleLogout}
                                disabled={isLoggingOut}
                            >
                                {isLoggingOut ? "Loggar ut..." : "Logga ut"}
                            </button>
                        </div>
                    </div>
                </div>,
                document.body
            )}

        </aside>
    )
}


export default Sidebar;