import { Routes, Route, Navigate, useNavigate } from "react-router-dom";
import type { PageId } from "./types/navigation";
import { paths } from "./utils/paths";
import Login from "./components/Authentication/Login"
import Home from "./components/Home";
import ProtectedRoute from "./components/Authentication/ProtectedRoute";
import PublicRoute from "./components/Authentication/PublicRoute";
import ImportVismaGoods from "./components/Imports/VismaGoods/ImportVismaGoods";
import ImportVismaServices from "./components/Imports/VismaServices/ImportVismaServices";
import ImportMobigo from "./components/Imports/Mobigo/ImportMobigo";
import ImportHistory from "./components/Imports/ImportHistory";
import Imports from "./pages/Imports";
import Scope31 from "./pages/Scope31";
import Scope311 from "./pages/Scope311";
import Scope312 from "./pages/Scope312";
import Exports from "./pages/Exports";
import AtmozExport from "./pages/AtmozExport";
import Users from "./pages/Users";
import ServiceAccounts from "./pages/ServiceAccounts";
import Vehicles from "./pages/Vehicles";

function App() {
  const navigate = useNavigate();

  // Until the pages open each other themselves
  function openPage(page: PageId) {
      navigate(paths[page]);
  }

  return (
      <Routes>
          {/* Routes for users who are not logged in */}
          <Route element={<PublicRoute/>}>
              <Route index element={<Navigate to="/login" replace/>}/>
              <Route path="/login" element={<Login/>}/>
          </Route>

          {/* Routes for authenticated users. Home draws the menu around every page */}
          <Route element={<ProtectedRoute/>}>
              <Route element={<Home/>}>
                  <Route path={paths["imports"]} element={<Imports onSelect={openPage}/>}/>
                  <Route path={paths["visma-goods"]} element={<ImportVismaGoods onBack={() => openPage("imports")}/>}/>
                  <Route path={paths["visma-services"]} element={<ImportVismaServices onBack={() => openPage("imports")}/>}/>
                  <Route path={paths["mobigo"]} element={<ImportMobigo onBack={() => openPage("imports")}/>}/>
                  <Route path={paths["history"]} element={<ImportHistory onBack={() => openPage("imports")}/>}/>

                  <Route path={paths["scope-3.1"]} element={<Scope31/>}/>
                  <Route path={paths["scope-3.11"]} element={<Scope311/>}/>
                  <Route path={paths["scope-3.12"]} element={<Scope312/>}/>

                  <Route path={paths["exports"]} element={<Exports onSelect={openPage}/>}/>
                  <Route path={paths["atmoz-export"]} element={<AtmozExport onBack={() => openPage("exports")}/>}/>

                  <Route path={paths["users"]} element={<Users/>}/>
                  <Route path={paths["service-accounts"]} element={<ServiceAccounts/>}/>
                  <Route path={paths["vehicles"]} element={<Vehicles/>}/>
              </Route>
          </Route>
      </Routes>
  );
}

export default App;
