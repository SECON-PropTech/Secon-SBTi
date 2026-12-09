import { useState } from "react";
import type { PageId } from "../types/navigation";

import Sidebar from "../components/Sidebar";
import Scope31 from "../pages/Scope31";
import Scope311 from "../pages/Scope311";
import Scope312 from "../pages/Scope312";
import Imports from "../pages/Imports";
import ImportVisma4010 from "./Imports/ImportVisma4010";
import ImportMobigo from "./Imports/ImportMobigo";
import ImportHistory from "./Imports/ImportHistory";
import Users from "../pages/Users";
import AtmozExport from "../pages/AtmozExport";

function Home() {
  const [activePage, setActivePage] = useState<PageId>("imports");
  // The export page opens on the year that was selected on the Scope 3.1 page.
  const [atmozExportYear, setAtmozExportYear] = useState(String(new Date().getFullYear()));

  function openAtmozExport(year: string) {
      setAtmozExportYear(year);
      setActivePage("atmoz-export");
  }

  const pageComponents = {
      "scope-3.1": <Scope31 onExportToAtmoz={openAtmozExport} />,
      "scope-3.11": <Scope311 />,
      "scope-3.12": <Scope312 />,
      "imports": <Imports onSelect={setActivePage} />,
      "visma-4010": <ImportVisma4010 onBack={() => setActivePage("imports")} />,
      "mobigo": <ImportMobigo onBack={() => setActivePage("imports")} />,
      "history": <ImportHistory onBack={() => setActivePage("imports")} />,
      "users": <Users />,
      "atmoz-export": <AtmozExport initialYear={atmozExportYear} onBack={() => setActivePage("scope-3.1")} />,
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