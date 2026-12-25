import Scope31Overview from "../components/Scope31/Scope31Overview";
import "../components/Scope311/EnergyConsumption.css";
import { useEffect, useState } from "react";
import { Navigate } from "react-router-dom";
import { getCurrentUser } from "../Services/authService";
import type { CurrentUser } from "../types/auth";

function Scope31() {
  const [user, setUser] = useState<CurrentUser | null>();
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;

    getCurrentUser()
      .then((currentUser) => {
        if (active) setUser(currentUser);
      })
      .catch(() => {
        if (active) setError("Kunde inte kontrollera behörigheten för Scope 3.1. Försök igen.");
      });

    return () => { active = false; };
  }, []);

  if (error) {
    return <div className="alert alert-danger" role="alert">{error}</div>;
  }
  if (user === undefined) {
    return <p>Kontrollerar behörigheter...</p>;
  }
  if (user === null) {
    return <Navigate to="/login" replace />;
  }
  if (!user.permissions.includes("ReadPurchasedGoodsAndServices")) {
    return <div className="alert alert-danger" role="alert">Du saknar behörighet att visa Scope 3.1.</div>;
  }

  return <Scope31Overview canWrite={user.permissions.includes("WritePurchasedGoodsAndServices")} />;
}

export default Scope31;
