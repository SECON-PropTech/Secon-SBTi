import { Outlet } from "react-router-dom";
import Sidebar from "./Sidebar";

// The menu on the left and the open page on the right.
// The address decides which page is shown in <Outlet/>, see App.tsx.
function AppLayout() {
  return (
    <div className="app-layout">
      <Sidebar/>

      <main className="app-main">
        <Outlet/>
      </main>
    </div>
  );
}

export default AppLayout;


