import { useEffect, useRef, useState } from "react";
import PurchaseForm from "./PurchaseForm";
import PurchaseTable from "./PurchaseTable";
import SupplierAllocationForm from "./SupplierAllocationForm";
import AnnualPurchaseSummary from "./AnnualPurchaseSummary";
import "./Scope31.css";

import type {
  DemoPurchase,
  Purchase,
  PurchaseFormData,
  PurchaseType,
} from "../../types/purchases";
import {
  getPurchasedGoods,
  savePurchasedGood,
} from "../../Services/purchasedGoodsService";
import {
  getSuppliers,
  type SupplierOption,
} from "../../Services/suppliersService";


/** Converts a saved good to the row format shared by the table and form. */
function toPurchaseRow(good: Purchase): DemoPurchase {
  return {
    id: good.id,
    type: "goods",
    unit: good.unit,
    categories: good.categories,
    data: {
      name: good.goodsName ?? "",
      supplierId: good.supplierId,
      accountNo: good.accountNo ?? "",
      amount: String(good.value),
      transactionDate: good.transactionDate,
      measurementQuality: good.measurementQuality,
      comment: good.comment ?? "",
    },
  };
}

/** Displays and manages purchased goods and services for a reporting year. */
export default function Scope31Overview() {
  const [activeTab, setActiveTab] = useState<PurchaseType>("goods");
  const currentYear = new Date().getFullYear();
  const [selectedPeriod, setSelectedPeriod] = useState(String(currentYear));
  const [reportReloadCount, setReportReloadCount] = useState(0);

  const [purchases, setPurchases] = useState<DemoPurchase[]>([]);
  const [allocationEditingId, setAllocationEditingId] = useState<string | null>(null);

  // null means the list is unavailable. [] means it loaded without suppliers.
  const [suppliers, setSuppliers] = useState<SupplierOption[] | null>(null);
  const [supplierLoadError, setSupplierLoadError] = useState("");

  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [message, setMessage] = useState("");

  const [isLoading, setIsLoading] = useState(false);
  const [loadError, setLoadError] = useState("");
  const [isSaving, setIsSaving] = useState(false);
  const [saveError, setSaveError] = useState("");
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const savingRef = useRef(false);

  // The table and form share one supplier list across reporting years.
  useEffect(() => {
    const controller = new AbortController();

    async function loadSuppliers() {
      try {
        const result = await getSuppliers(controller.signal);

        if (!controller.signal.aborted) {
          setSuppliers(result);
        }
      } catch (error) {
        if (controller.signal.aborted) return;

        setSupplierLoadError(
          error instanceof Error
            ? error.message
            : "Kunde inte hämta leverantörer."
        );
      }
    }

    void loadSuppliers();
    return () => controller.abort();
  }, []);

  // Reload goods when the user opens the goods tab or changes the year.
  useEffect(() => {
    if (activeTab !== "goods") return;

    const controller = new AbortController();

    async function loadGoods() {
      setIsLoading(true);
      setLoadError("");

      // Remove goods from the previous period and keep local demo services.
      setPurchases((currentPurchases) =>
        currentPurchases.filter((purchase) => purchase.type === "services")
      );

      try {
        const goods = await getPurchasedGoods(
          selectedPeriod,
          controller.signal
        );

        if (controller.signal.aborted) return;

        setPurchases((currentPurchases) => [
          ...currentPurchases.filter((purchase) => purchase.type === "services"),
          ...goods.map(toPurchaseRow),
        ]);
      } catch (error) {
        if (controller.signal.aborted) return;

        setLoadError(
          error instanceof Error ? error.message : "Kunde inte hämta varor."
        );
      } finally {
        if (!controller.signal.aborted) {
          setIsLoading(false);
        }
      }
    }

    void loadGoods();
    return () => controller.abort();
  }, [activeTab, selectedPeriod]);

  const visiblePurchases = purchases.filter(
    (purchase) =>
      purchase.type === activeTab &&
      purchase.data.transactionDate.startsWith(selectedPeriod)
  );

  const editingPurchase = visiblePurchases.find(
    (purchase) => purchase.id === editingId
  );

  // Goods edits replace the details in the open table row.
  const inlineEditingId =
    activeTab === "goods" && isFormOpen ? editingId : null;

  const allocationPurchase = visiblePurchases.find(
    (purchase) => purchase.id === allocationEditingId
  );
  const navigationDisabled =
    isSaving || inlineEditingId !== null || allocationEditingId !== null;

  function handleAdd() {
    if (savingRef.current || (activeTab === "goods" && isLoading)) return;

    setFieldErrors({});
    setSaveError("");
    setEditingId(null);
    setIsFormOpen(true);
    setMessage("");
  }

  
  function handleEdit(id: string) {
    if (savingRef.current) return;

    const purchase = visiblePurchases.find((row) => row.id === id);
    if (purchase?.unit === "st") return;

    setFieldErrors({});
    setSaveError("");
    setEditingId(id);
    setIsFormOpen(true);
    setMessage("");
  }

  function handleCancel() {
    setFieldErrors({});
    setSaveError("");
    setIsFormOpen(false);
    setEditingId(null);
  }

  function handleTabChange(type: PurchaseType) {
    setActiveTab(type);
    handleCancel();
    setMessage("");
  }

  function handlePeriodChange(year: string) {
    setSelectedPeriod(year);
    handleCancel();
    setMessage("");
  }

  async function handleSave(formData: PurchaseFormData) {
    if (savingRef.current || (activeTab === "goods" && isLoading)) return;

    if (activeTab === "goods") {
      savingRef.current = true;
      setIsSaving(true);
      setFieldErrors({});
      setSaveError("");
      setMessage("");

      try {
        const result = await savePurchasedGood(formData, editingId);

        // Keep the form mounted so the user can correct the draft.
        if (result.purchase === null) {
          setFieldErrors(result.fieldErrors);
          setSaveError(result.message);
          return;
        }

        const savedPurchase = toPurchaseRow(result.purchase);

        setPurchases((currentPurchases) => {
          if (editingId === null) {
            return [...currentPurchases, savedPurchase];
          }

          return currentPurchases.map((purchase) =>
            purchase.id === editingId ? savedPurchase : purchase
          );
        });

        setMessage("Varan har sparats.");
        setReportReloadCount((count) => count + 1);
        handleCancel();
      } catch (error) {
        setSaveError(
          error instanceof Error ? error.message : "Kunde inte spara varan."
        );
      } finally {
        savingRef.current = false;
        setIsSaving(false);
      }

      return;
    }

    // Services stay in local state until the service API is connected.
    if (editingId !== null) {
      setPurchases((currentPurchases) =>
        currentPurchases.map((purchase) =>
          purchase.id === editingId
            ? { ...purchase, data: { ...formData } }
            : purchase
        )
      );
    } else {
      const newPurchase: DemoPurchase = {
        id: crypto.randomUUID(),
        type: activeTab,
        data: { ...formData },
      };

      setPurchases((currentPurchases) => [...currentPurchases, newPurchase]);
    }

    setMessage("Tjänsten visas i demoläge och är inte sparad i databasen.");
    handleCancel();
  }

  const purchaseForm = isFormOpen && inlineEditingId === null ? (
    <PurchaseForm
      key={`${activeTab}-${editingId ?? "new"}`}
      type={activeTab}
      initialData={editingPurchase?.data}
      isEditing={editingId !== null}
      selectedPeriod={selectedPeriod}
      onSave={handleSave}
      onCancel={handleCancel}
      isSaving={isSaving}
      error={saveError}
      fieldErrors={fieldErrors}
      suppliers={suppliers}
      supplierLoadError={supplierLoadError}
    />
  ) : null;

  return (
    <main className="scope31">
      <h1>Scope 3.1: Köpta varor och tjänster</h1>
      <p>Registrera och redigera inköp för en vald rapporteringsperiod.</p>

      {activeTab === "services" && (
        <p>(Just nu i demoläge. Allt försvinner när sidan laddas om.)</p>
      )}

      <label htmlFor="period">Rapporteringsperiod</label>
      <select
        id="period"
        value={selectedPeriod}
        disabled={navigationDisabled}
        onChange={(event) => handlePeriodChange(event.target.value)}
      >
        {Array.from({ length: currentYear - 2019 }, (_, index) => currentYear - index).map((year) => (
          <option key={year} value={year}>{year}</option>
        ))}
      </select>
      <p>Rapportperiod: {selectedPeriod}-01-01 – {selectedPeriod}-12-31</p>
      <AnnualPurchaseSummary key={`${selectedPeriod}-${reportReloadCount}`} year={selectedPeriod} />

      <nav aria-label="Typ av inköp">
        <button
          type="button"
          aria-pressed={activeTab === "goods"}
          disabled={navigationDisabled}
          onClick={() => handleTabChange("goods")}
        >
          Varor
        </button>

        <button
          type="button"
          aria-pressed={activeTab === "services"}
          disabled={navigationDisabled}
          onClick={() => handleTabChange("services")}
        >
          Tjänster
        </button>
      </nav>

      <button
        type="button"
        className="scope31__primary"
        onClick={handleAdd}
        disabled={navigationDisabled || (activeTab === "goods" && isLoading)}
      >
        Lägg till {activeTab === "goods" ? "vara" : "tjänst"}
      </button>
      {activeTab === "goods" && inlineEditingId === null && purchaseForm}

      {message && <p role="status">{message}</p>}

      {activeTab === "goods" && isLoading && (
        <p role="status">Hämtar varor...</p>
      )}

      {activeTab === "goods" && loadError && (
        <p role="alert">{loadError}</p>
      )}

      {/* When the form is open, it shows this error by the supplier field. */}
      {activeTab === "goods" && supplierLoadError && !isFormOpen && (
        <p role="alert">{supplierLoadError}</p>
      )}

      {visiblePurchases.length > 0 && (
      <PurchaseTable
        key={`${activeTab}-${selectedPeriod}`}
        purchases={visiblePurchases}
        suppliers={suppliers}
        activeTab={activeTab}
        isSaving={isSaving}
        onEdit={handleEdit}
        editingPurchaseId={inlineEditingId}
        renderDetails={(purchase, isEditing) => (
          <PurchaseForm
            type="goods"
            initialData={purchase.data}
            isEditing={isEditing}
            selectedPeriod={selectedPeriod}
            onSave={handleSave}
            onCancel={handleCancel}
            isSaving={isSaving}
            error={saveError}
            fieldErrors={fieldErrors}
            suppliers={suppliers}
            supplierLoadError={supplierLoadError}
            details={{
              purchase,
              canEditAllocation: !isFormOpen && !isSaving && Boolean(purchase.data.supplierId),
              onEditAllocation: () => {
                setMessage("");
                setAllocationEditingId(purchase.id);
              },
            }}
          />
        
        )}
        allocationEditingId={allocationEditingId}
        allocationForm={allocationPurchase && (
          <SupplierAllocationForm
            supplierId={allocationPurchase.data.supplierId}
            supplierName={suppliers?.find(
              (supplier) => supplier.id === allocationPurchase.data.supplierId
            )?.name}
            onCancel={() => setAllocationEditingId(null)}
            onSaved={(allocations) => {
              const supplierId = allocationPurchase.data.supplierId;

              setPurchases((current) => current.map((purchase) =>
                purchase.type === "goods" && purchase.data.supplierId === supplierId
                  ? { ...purchase, categories: allocations }
                  : purchase
              ));
              setAllocationEditingId(null);
              setMessage("Leverantörens fördelning har sparats.");
            }}
          />
        )}
      />
      )}

      {visiblePurchases.length === 0 &&
        (activeTab === "services" || (!isLoading && !loadError)) && (
          <div className="scope31__table-panel">
            <p className="small text-secondary mb-0">
              Inga registreringar för {selectedPeriod}.
            </p>
          </div>
        )
      }
        


      {/* New entries and service edits open below the table. */}
      {activeTab === "services" && purchaseForm}
    </main>
  );
}
