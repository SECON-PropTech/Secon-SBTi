import { Outlet, useLocation, useNavigate } from "react-router-dom";
import type { PageId } from "../types/navigation";
import { paths } from "../utils/paths";
import Sidebar from "./Sidebar";

// The menu on the left and the open page on the right.
// The address decides which page is shown in <Outlet/>, see App.tsx.
function Home() {
  const navigate = useNavigate();
  const { pathname } = useLocation();

  const pages = Object.keys(paths) as PageId[];
  const activePage = pages.find((page) => paths[page] === pathname) ?? null;

  return (
    <div className="app-layout">
      <Sidebar activePage={activePage} onSelect={(page) => navigate(paths[page])}/>

      <main className="app-main">
        <Outlet/>
      </main>
    </div>
  );
}

export default Home;

