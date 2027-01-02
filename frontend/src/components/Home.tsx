import { useState } from "react";
import type { PageId } from "../types/navigation";

import Sidebar from "../components/Sidebar";
import Scope31 from "../pages/Scope31";
import Scope311 from "../pages/Scope311";
import Scope312 from "../pages/Scope312";
import Imports from "../pages/Imports";
import ImportVismaGoods from "./Imports/VismaGoods/ImportVismaGoods";
import ImportVismaServices from "./Imports/VismaServices/ImportVismaServices";
import ImportMobigo from "./Imports/Mobigo/ImportMobigo";
import ImportHistory from "./Imports/ImportHistory";
import Users from "../pages/Users";
import Exports from "../pages/Exports";
import AtmozExport from "../pages/AtmozExport";
import AtmozScope311Export from "../pages/AtmozScope311Export";
import AtmozScope312Export from "../pages/AtmozScope312Export";
import ServiceAccounts from "../pages/ServiceAccounts";
import Vehicles from "../pages/Vehicles";

function Home() {
  const [activePage, setActivePage] = useState<PageId>("imports");

  const pageComponents = {
      "scope-3.1": <Scope31 />,
      "scope-3.11": <Scope311 />,
      "scope-3.12": <Scope312 />,
      "imports": <Imports onSelect={setActivePage} />,
      "visma-goods": <ImportVismaGoods onBack={() => setActivePage("imports")} />,
      "visma-services": <ImportVismaServices onBack={() => setActivePage("imports")} />,
      "mobigo": <ImportMobigo onBack={() => setActivePage("imports")} />,
      "history": <ImportHistory onBack={() => setActivePage("imports")} />,
      "users": <Users />,
      "exports": <Exports onSelect={setActivePage} />,
      "atmoz-export": <AtmozExport onBack={() => setActivePage("exports")} />,
      "atmoz-scope311-export": <AtmozScope311Export onBack={() => setActivePage("exports")}/>,
      "atmoz-scope312-export": <AtmozScope312Export onBack={() => setActivePage("exports")} />,
      "service-accounts": <ServiceAccounts />,
      "vehicles": <Vehicles />,
  };

  return (
    <div className="app-layout">
      <Sidebar
        activePage={activePage}
        onSelect={setActivePage}
      />

      <main className="app-main">
        {pageComponents[activePage]}
      </main>
    </div>
  );
}

export default Home;