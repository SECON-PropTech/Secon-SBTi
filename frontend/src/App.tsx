import { Routes, Route, Navigate } from "react-router-dom";
import { paths } from "./utils/paths";
import Login from "./components/Authentication/Login"
import AppLayout from "./components/Layout/AppLayout";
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
import AtmozScope312Export from "./pages/AtmozScope312Export";
import Users from "./pages/Users";
import ProductsAndMaterials from "./pages/ProductsAndMaterials";
import ServiceAccounts from "./pages/ServiceAccounts";
import Vehicles from "./pages/Vehicles";

function App() {

  return (
      <Routes>
          {/* Routes for users who are not logged in */}
          <Route element={<PublicRoute/>}>
              <Route index element={<Navigate to="/login" replace/>}/>
              <Route path="/login" element={<Login/>}/>
          </Route>

          {/*Routes for authenticated users. AppLayout draws the menu around every page. */}
          <Route element={<ProtectedRoute/>}>
              <Route element={<AppLayout/>}>
                  <Route path={paths["imports"]} element={<Imports/>}/>
                  <Route path={paths["visma-goods"]} element={<ImportVismaGoods/>}/>
                  <Route path={paths["visma-services"]} element={<ImportVismaServices/>}/>
                  <Route path={paths["mobigo"]} element={<ImportMobigo/>}/>
                  <Route path={paths["history"]} element={<ImportHistory/>}/>

                  <Route path={paths["scope-3.1"]} element={<Scope31/>}/>
                  <Route path={paths["scope-3.11"]} element={<Scope311/>}/>
                  <Route path={paths["scope-3.12"]} element={<Scope312/>}/>

                  <Route path={paths["exports"]} element={<Exports/>}/>
                  <Route path={paths["atmoz-export"]} element={<AtmozExport/>}/>
                  <Route path={paths["atmoz-scope312-export"]} element={<AtmozScope312Export/>}/>

                  <Route path={paths["users"]} element={<Users/>}/>
                  <Route path={paths["product-groups"]} element={<ProductsAndMaterials tab="groups"/>}/>
                  <Route path={paths["materials"]} element={<ProductsAndMaterials tab="materials"/>}/>
                  <Route path={paths["service-accounts"]} element={<ServiceAccounts/>}/>
                  <Route path={paths["vehicles"]} element={<Vehicles/>}/>
              </Route>
          </Route>
          {/* An address that doesn't exist goes to the start page */}
          <Route path="*" element={<Navigate to={paths["imports"]} replace/>}/>
      </Routes>
  );
}

export default App;
