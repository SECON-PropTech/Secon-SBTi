import { useEffect, useRef, useState } from "react";
import { ChevronDown, ChevronsDown, Plus } from "lucide-react";

import PurchaseForm from "./PurchaseForm";
import PurchaseTable from "./PurchaseTable";

import PurchasedServicesTable from "./PurchasedServicesTable";
import {
  getPurchasedServices,
  serviceRowId,
  type PurchasedServiceResponse,
} from "../../Services/purchasedServicesService";

import SupplierPurchaseGroups from "./SupplierPurchaseGroups";
import { PurchaseAllocation } from "./PurchaseDetails";
import SupplierAllocationForm from "./SupplierAllocationForm";
import AnnualPurchaseSummary from "./AnnualPurchaseSummary";
import Tooltip from "../Scope311/Tooltip";
import YearPicker from "../Scope311/YearPicker";
import { useYear } from "../../hooks/useYear";
import { useOpenRow } from "../../hooks/useOpenRow";
import type { PurchaseEdit } from "./PurchaseRowFields";
import {
  emptyPurchaseDraft,
  errorKeyFor,
  findPurchaseErrors,
  isDirty,
  normalizeAmount,
} from "../../utils/purchaseDraft";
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

// The id of the unsaved row that "Lägg till vara" puts at the top of the table.
const NEW_ROW_ID = "new-row";

function supplierGroupId(purchase: DemoPurchase) {
  return "supplier:" + purchase.data.supplierId;
}

/** Displays and manages purchased goods and services for a reporting year. */
export default function Scope31Overview({ canWrite }: { canWrite: boolean }) {
  // The supplier or service in the address. It is open from the start, on the right tab.
  const [openRow, setOpenRow] = useOpenRow("row");
  const [activeTab, setActiveTab] = useState<PurchaseType>(openRow?.startsWith("service:") ? "services" : "goods");

  const [year, setYear] = useYear();
  const selectedPeriod = String(year);
  const [reportReloadCount, setReportReloadCount] = useState(0);
  const [serviceEditor, setServiceEditor] = useState<"new" | PurchasedServiceResponse | null>(null);

  const [servicesResult, setServicesResult] = useState<{
  year: string;
  rows: PurchasedServiceResponse[];
  error: string;
} | null>(null);

  const [purchases, setPurchases] = useState<DemoPurchase[]>([]);
  const loadedGoodsYear = useRef<string | null>(null);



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

  const [onlyMissing, setOnlyMissing] = useState(false);
  const [manuallyExpanded, setExpandedIds] = useState<Set<string>>(() => new Set());

  const [isAddMenuOpen, setIsAddMenuOpen] = useState(false);
  const addMenu = useRef<HTMLDivElement | null>(null);

  // The row that was just saved, so it can flash green.
  const [savedId, setSavedId] = useState<string | null>(null);

  // The draft for the row that is being edited in the table.
  const [draftRowId, setDraftRowId] = useState<string | null>(null);
  const [draft, setDraft] = useState<PurchaseFormData>(emptyPurchaseDraft);
  const [draftErrors, setDraftErrors] = useState<Record<string, string>>({});

  // Close the add menu on an outside click or Escape.
  useEffect(() => {
    if (!isAddMenuOpen) { return; }

    function handleClick(event: MouseEvent) {
      if (addMenu.current !== null && !addMenu.current.contains(event.target as Node)) {
        setIsAddMenuOpen(false);
      }
    }

    function handleKey(event: KeyboardEvent) {
      if (event.key === "Escape") { setIsAddMenuOpen(false); }
    }

    document.addEventListener("mousedown", handleClick);
    document.addEventListener("keydown", handleKey);

    // Without this the listeners stack up every time the menu opens.
    return () => {
      document.removeEventListener("mousedown", handleClick);
      document.removeEventListener("keydown", handleKey);
    };
  }, [isAddMenuOpen]);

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

  // Load services even on the Goods tab so the Services tab can show its count.
  useEffect(() => {
    const controller = new AbortController();

    async function loadServices() {
      try {
        const rows = await getPurchasedServices(selectedPeriod, controller.signal);

        if (!controller.signal.aborted) {
          setServicesResult({ year: selectedPeriod, rows, error: "" });
        }
      } catch (error) {
        if (!controller.signal.aborted) {
          setServicesResult((current) => ({
            year: selectedPeriod,
            //keep the current year's rows mounted when a refresh fails.
            rows: current?.year === selectedPeriod ? current.rows : [],
            error: error instanceof Error ? error.message : "Kunde inte hämta tjänster.",
          }));
        }
      }
    }

    void loadServices();
    return () => controller.abort();
  }, [selectedPeriod, reportReloadCount]);

  // Reload goods when the user opens the goods tab or changes the year.
  // A link can open the services tab first, and then the goods are loaded once for the count.
  useEffect(() => {
    if (activeTab !== "goods" && loadedGoodsYear.current === selectedPeriod) return;

    const controller = new AbortController();

    async function loadGoods() {
      setIsLoading(true);
      setLoadError("");

      // Remove goods from the previous period. Keep local demo services, and keep an
      // unsaved new row so it is not wiped out by a tab change.
      setPurchases((currentPurchases) =>
        currentPurchases.filter(
          (purchase) => purchase.type === "services" || purchase.id === NEW_ROW_ID
        )
      );

      try {
        const goods = await getPurchasedGoods(
          selectedPeriod,
          controller.signal
        );

        if (controller.signal.aborted) return;

        setPurchases((currentPurchases) => [
          ...currentPurchases.filter((purchase) => purchase.id === NEW_ROW_ID),
          ...currentPurchases.filter((purchase) => purchase.type === "services"),
          ...goods.map(toPurchaseRow),
        ]);
        loadedGoodsYear.current = selectedPeriod;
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

  function handleAdd(type: PurchaseType) {
    if (!canWrite || savingRef.current || (type === "goods" && isLoading)) return;

    setIsAddMenuOpen(false);

    if (type !== activeTab) {
      handleTabChange(type);
    }

    setFieldErrors({});
    setSaveError("");
    setMessage("");

    // Services are still edited in the form below the table.
    if (type === "services") {
      setEditingId(null);
      setIsFormOpen(true);
      return;
    }

    const today = new Date().toISOString().slice(0, 10);

    const newRow: DemoPurchase = {
      id: NEW_ROW_ID,
      type,
      data: {
        ...emptyPurchaseDraft,
        // The date has to belong to the selected year, or the save is refused.
        transactionDate: today.startsWith(selectedPeriod)
          ? today
          : `${selectedPeriod}-01-01`,
      },
    };

    setPurchases((current) => [
      newRow,
      ...current.filter((purchase) => purchase.id !== NEW_ROW_ID),
    ]);
    setOnlyMissing(false);
    setEditingId(NEW_ROW_ID);
    setExpandedIds((current) => new Set(current).add(NEW_ROW_ID));
    setIsFormOpen(true);
  }

  function handleEdit(id: string) {
    if (!canWrite || savingRef.current) return;

    const purchase = purchases.find((row) => row.id === id);
    if (purchase?.unit === "st") return;

    setFieldErrors({});
    setSaveError("");
    setEditingId(id);
    setExpandedIds((current) => new Set(current).add(id));
    setIsFormOpen(true);
    setMessage("");
  }

  function handleCancel() {
    // An unsaved new row disappears when the user gives up on it.
    setPurchases((current) => current.filter((purchase) => purchase.id !== NEW_ROW_ID));
    setFieldErrors({});
    setSaveError("");
    setIsFormOpen(false);
    setEditingId(null);
  }

  function handleTabChange(type: PurchaseType) {
    if (type !== activeTab) setOpenRow(null);
    setActiveTab(type);
    setOnlyMissing(false);
    handleCancel();
    setMessage("");
  }

  function handlePeriodChange(newYear: number) {
    if (serviceEditor !== null) return;

    setExpandedIds(new Set());
    setYear(newYear);
    handleCancel();
    setMessage("");
  }

  async function handleSave(formData: PurchaseFormData) {
    if (!canWrite || savingRef.current || (activeTab === "goods" && isLoading)) return;

    if (activeTab === "goods") {
      savingRef.current = true;
      setIsSaving(true);
      setFieldErrors({});
      setSaveError("");
      setMessage("");

      try {
        const isNewRow = editingId === null || editingId === NEW_ROW_ID;
        const result = await savePurchasedGood(formData, isNewRow ? null : editingId);

        // Keep the draft so the user can correct it.
        if (result.purchase === null) {
          setFieldErrors(result.fieldErrors);
          setSaveError(result.message);
          return;
        }

        const savedPurchase = toPurchaseRow(result.purchase);

        setPurchases((currentPurchases) => {
          const withoutNewRow = currentPurchases.filter(
            (purchase) => purchase.id !== NEW_ROW_ID
          );

          if (isNewRow) {
            return [savedPurchase, ...withoutNewRow];
          }

          return withoutNewRow.map((purchase) =>
            purchase.id === editingId ? savedPurchase : purchase
          );
        });

        setExpandedIds((current) => new Set(current).add(supplierGroupId(savedPurchase)));
        setSavedId(savedPurchase.id);
        window.setTimeout(() => setSavedId(null), 1200);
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


  // Everything in the selected year, both tabs. The chip counts use this.
  const periodPurchases = purchases.filter((purchase) =>
    purchase.data.transactionDate.startsWith(selectedPeriod)
  );

  const tabPurchases = periodPurchases.filter(
    (purchase) => purchase.type === activeTab
  );

  const goodsCount = periodPurchases.filter((purchase) => purchase.type === "goods").length;
  const currentServices = servicesResult?.year === selectedPeriod ? servicesResult : null;
  const services = currentServices?.rows ?? [];
  const uncategorizedServices = services.filter((service) => !service.serviceCategoryName?.trim());
  const visibleServices = onlyMissing ? uncategorizedServices : services;

  const servicesCount = services.length;
  const missingCount = activeTab === "goods"
    ? tabPurchases.filter((purchase) => !purchase.data.name).length
    : uncategorizedServices.length;
  const visiblePurchases = onlyMissing
    ? tabPurchases.filter((purchase) => !purchase.data.name)
    : tabPurchases;

  const editingPurchase = visiblePurchases.find(
    (purchase) => purchase.id === editingId
  );

  // Goods are edited in the table row. Services use the form below the table.
  const inlineEditingId =
    activeTab === "goods" && isFormOpen ? editingId : null;

  const editingRow = visiblePurchases.find(
    (purchase) => purchase.id === inlineEditingId
  );

  const savedDraft = editingRow?.data ?? emptyPurchaseDraft;

  // Resetting the draft while rendering is how React wants state that follows a prop.
  // PurchaseForm does the same thing with its wasEditing block.
  if (draftRowId !== inlineEditingId) {
    setDraftRowId(inlineEditingId);
    setDraft(savedDraft);
    setDraftErrors({});
  }

  // The lines above re-render immediately, so this pass still sees the old draft.
  const currentDraft = draftRowId === inlineEditingId ? draft : savedDraft;
  const currentErrors = draftRowId === inlineEditingId ? draftErrors : {};

  const edit: PurchaseEdit = {
    data: currentDraft,
    setField(field, value) {
      setDraft((current) => ({ ...current, [field]: value }));
      setDraftErrors((current) => {
        const next = { ...current };
        delete next[errorKeyFor(field)];
        return next;
      });
    },
    // Backend field names may start with an upper-case letter.
    fieldError(field) {
      const key = errorKeyFor(field);

      if (currentErrors[key]) {
        return currentErrors[key];
      }

      const fromBackend = Object.entries(fieldErrors).find(
        ([name]) => name.toLowerCase() === key.toLowerCase()
      );

      return fromBackend ? fromBackend[1].join(" ") : "";
    },
    canSave:
      canWrite &&
      isDirty(currentDraft, savedDraft) &&
      !(activeTab === "goods" && (suppliers?.length ?? 0) === 0),
    save() {
      const errors = findPurchaseErrors({
        draft: currentDraft,
        type: activeTab,
        selectedPeriod,
        suppliers,
      });

      if (Object.keys(errors).length > 0) {
        setDraftErrors(errors);
        return;
      }

      void handleSave({ ...currentDraft, amount: normalizeAmount(currentDraft.amount) });
    },
  };

  const goodsLink = activeTab === "goods" ? openRow : null;
  const purchaseId = goodsLink?.startsWith("purchase:")
    ? goodsLink.slice("purchase:".length)
    : null;
  const allocationSupplierId = goodsLink?.startsWith("allocation:")
    ? goodsLink.slice("allocation:".length)
    : null;

  const linkedPurchase = purchaseId
    ? visiblePurchases.find((row) => row.id !== NEW_ROW_ID && row.id === purchaseId)
    : undefined;
  const allocationRow = allocationSupplierId
    ? visiblePurchases.find((row) =>
        row.id !== NEW_ROW_ID && row.data.supplierId === allocationSupplierId)
    : undefined;
  const allocationPurchase = canWrite ? allocationRow : undefined;
  const allocationEditingId = allocationPurchase?.id ?? null;

  const linkedGoodsRow = linkedPurchase ?? allocationRow;
  const linkedGroupId = linkedGoodsRow ? supplierGroupId(linkedGoodsRow) : null;
  const expandedIds = new Set(manuallyExpanded);
  if (openRow?.startsWith("supplier:") || openRow?.startsWith("service:")) {
    expandedIds.add(openRow);
  }
  if (linkedGroupId) expandedIds.add(linkedGroupId);
  if (linkedPurchase) expandedIds.add(linkedPurchase.id);

  const navigationDisabled =
    isSaving || serviceEditor !== null || inlineEditingId !== null || allocationEditingId !== null;

  function toggleDetails(id: string) {
    const next = new Set(expandedIds);
    const closing = next.has(id);
    if (closing) next.delete(id);
    else next.add(id);
    setExpandedIds(next);

    if (id.startsWith("supplier:") || id.startsWith("service:")) {
      if (!closing) setOpenRow(id);
      else if (openRow === id || linkedGroupId === id) setOpenRow(null);
      return;
    }

    const purchase = visiblePurchases.find((row) => row.id === id);
    if (!purchase || id === NEW_ROW_ID) return;

    if (!closing) setOpenRow("purchase:" + id);
    else if (linkedPurchase?.id === id) setOpenRow(supplierGroupId(purchase));
  }

  const goodsGroups = new Map<string, DemoPurchase[]>();
  if (activeTab === "goods") {
    for (const purchase of visiblePurchases) {
      if (purchase.id === NEW_ROW_ID) continue;

      const id = supplierGroupId(purchase);
      const group = goodsGroups.get(id);
      if (group) group.push(purchase);
      else goodsGroups.set(id, [purchase]);
    }
  }

  const visibleRowIds = activeTab === "services"
    ? visibleServices.map(serviceRowId)
    : [...goodsGroups.keys()];

  const allExpanded = visibleRowIds.length > 0 &&
    visibleRowIds.every((id) => expandedIds.has(id));

  function toggleAll() {
    const next = new Set(expandedIds);
    for (const id of visibleRowIds) {
      if (allExpanded) next.delete(id);
      else next.add(id);
    }
    setExpandedIds(next);
    if (allExpanded) setOpenRow(null);
  }

  const VisiblePurchaseTable = activeTab === "goods" ? SupplierPurchaseGroups : PurchaseTable;

  const purchaseForm = canWrite && isFormOpen && inlineEditingId === null ? (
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
    <div className="energy-page scope31">
      <div className="d-flex justify-content-between align-items-start gap-3 border-bottom pb-4">
        <div>
          <h1 className="fs-2 fw-bold my-1">Köpta varor och tjänster</h1>
          <p className="text-secondary mb-0">
            {canWrite
              ? "Registrera och redigera inköp för en vald rapporteringsperiod."
              : "Du har läsbehörighet och kan se inköp för en vald rapporteringsperiod."}
          </p>
        </div>

        <YearPicker
          year={year}
          onChange={handlePeriodChange}
        />
      </div>

      <div className="scope31__summary">
        <AnnualPurchaseSummary
          key={`${selectedPeriod}-${reportReloadCount}`}
          year={selectedPeriod}
        />

        <div className="scope31__add-menu" ref={addMenu}>
          <button
            type="button"
            className="btn scope31__primary"
            aria-haspopup="menu"
            aria-expanded={isAddMenuOpen}
            disabled={!canWrite || navigationDisabled || isLoading}
            onClick={() => setIsAddMenuOpen((open) => !open)}
          >
            <Plus size={16} /> Lägg till inköp <ChevronDown size={14} />
          </button>

          {canWrite && isAddMenuOpen && (
            <div className="scope31__add-menu-list" role="menu">
              <button
                type="button"
                role="menuitem"
                className="scope31__add-menu-item"
                onClick={() => { setIsAddMenuOpen(false); handleAdd("goods"); }}
              >
                Lägg till vara
              </button>

              <button
                type="button"
                role="menuitem"
                className="scope31__add-menu-item"
                disabled={!canWrite || currentServices === null || Boolean(currentServices.error)}
                onClick={() => {
                  if (!canWrite) return;
                  setIsAddMenuOpen(false);
                  handleTabChange("services");
                  setExpandedIds(new Set());
                  setServiceEditor("new");
                }}
              >
                Lägg till tjänst
              </button>
            </div>
          )}
        </div>
      </div>

      {activeTab === "goods" && inlineEditingId === null && purchaseForm}

      <section className="scope31__box">
        {message && <div className="alert alert-success">{message}</div>}

        {activeTab === "goods" && loadError && (
          <div className="alert alert-danger">{loadError}</div>
        )}

        {activeTab === "goods" && supplierLoadError && !isFormOpen && (
          <div className="alert alert-danger">{supplierLoadError}</div>
        )}


        <div className="d-flex align-items-center justify-content-between gap-3 mb-3">
          <div className="d-flex flex-wrap align-items-center gap-2">
            <button
              type="button"
              className={activeTab === "goods"
                ? "btn scope31__chip scope31__chip-active"
                : "btn scope31__chip"}
              disabled={navigationDisabled}
              onClick={() => handleTabChange("goods")}
            >
              Varor <span className="scope31__chip-count">{goodsCount}</span>
            </button>

            <button
              type="button"
              className={activeTab === "services"
                ? "btn scope31__chip scope31__chip-active"
                : "btn scope31__chip"}
              disabled={navigationDisabled}
              onClick={() => handleTabChange("services")}
            >
              Tjänster <span className="scope31__chip-count">{servicesCount}</span>
            </button>

            <span className="scope31__divider mx-1" aria-hidden="true" />

            <button
              type="button"
              className={onlyMissing
                ? "btn scope31__chip scope31__chip-active"
                : "btn scope31__chip"}
              disabled={navigationDisabled}
              onClick={() => setOnlyMissing((current) => !current)}
            >
              Utan {activeTab === "goods" ? "varunamn" : "tjänstekategori"}
              <span className="scope31__chip-count">{missingCount}</span>
            </button>
          </div>

          <Tooltip text={allExpanded ? "Fäll ihop alla" : "Fäll ut alla"}>
            <button
              type="button"
              aria-label={allExpanded ? "Fäll ihop alla" : "Fäll ut alla"}
              aria-expanded={allExpanded}
              className="scope31__fold-button"
              disabled={navigationDisabled || visibleRowIds.length === 0}
              onClick={toggleAll}
            >
              <ChevronsDown size={18} className="scope31__fold-icon" />
            </button>
          </Tooltip>
        </div>

        {activeTab === "goods" && !isLoading && !loadError && visiblePurchases.length > 0 && (
          <VisiblePurchaseTable
            key={`${activeTab}-${selectedPeriod}`}
            purchases={visiblePurchases}
            groups={goodsGroups}
            draftId={NEW_ROW_ID}
            isFiltered={onlyMissing}
            suppliers={suppliers}
            activeTab={activeTab}
            expandedIds={expandedIds}
            onToggleDetails={toggleDetails}
            isSaving={isSaving}
            canEdit={canWrite}
            onEdit={handleEdit}
            onCancel={handleCancel}
            editingPurchaseId={inlineEditingId}
            savedId={savedId}
            edit={edit}
            saveError={saveError}
            renderAllocation={(purchase) => (
              <PurchaseAllocation
                purchase={purchase}
                canEditAllocation={canWrite && !navigationDisabled && Boolean(purchase.data.supplierId)}
                onEditAllocation={() => {
                  if (!canWrite) return;
                  setMessage("");
                  setOpenRow("allocation:" + purchase.data.supplierId);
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
                onCancel={() => setOpenRow(supplierGroupId(allocationPurchase))}
                onSaved={(allocations) => {
                  const supplierId = allocationPurchase.data.supplierId;

                  setPurchases((current) => current.map((purchase) =>
                    purchase.type === "goods" && purchase.data.supplierId === supplierId
                      ? { ...purchase, categories: allocations }
                      : purchase
                  ));
                  setOpenRow(supplierGroupId(allocationPurchase));
                  setSavedId(allocationPurchase.id);
                  window.setTimeout(() => setSavedId(null), 1200);
                }}
              />
            )}
          />
        )}

        {activeTab === "goods" && isLoading && (
          <p className="text-secondary mb-0" role="status">Hämtar varor…</p>
        )}

        {activeTab === "goods" && !isLoading && !loadError && visiblePurchases.length === 0 && (
          <p className="py-5 text-center text-secondary mb-0">
            {goodsCount === 0
              ? `Inga registreringar för ${selectedPeriod}.`
              : "Inga rader matchar filtret."}
          </p>
        )}

        {activeTab === "services" && currentServices?.error && (
          <div className="alert alert-danger" role="alert">
            {currentServices.error}
          </div>
        )}

        {activeTab === "services" && (
          currentServices === null ? (
            <p className="text-secondary mb-0" role="status">Hämtar tjänster…</p>
          ) : visibleServices.length === 0 && serviceEditor === null ? (
            currentServices.error ? null : (
              <p className="py-5 text-center text-secondary mb-0">
                {servicesCount === 0
                  ? `Inga registreringar för ${selectedPeriod}.`
                  : "Inga rader matchar filtret."}
              </p>
            )
          ) : (
            <PurchasedServicesTable
              year={selectedPeriod}
              services={visibleServices}
              editor={canWrite ? serviceEditor : null}
              expandedIds={expandedIds}
              onToggleDetails={toggleDetails}
              onCancel={() => setServiceEditor(null)}
              savedId={savedId}
              onSaved={(savedService) => {
                const id = serviceRowId(savedService);
                const isNew = serviceEditor === "new";

                // Show the saved row immediately, including newly created services.
                setServicesResult((current) => {
                  if (!current || current.year !== selectedPeriod) return current;

                  const rows = isNew
                    ? [savedService, ...current.rows]
                    : current.rows.map((row) => serviceRowId(row) === id ? savedService : row);

                  return { ...current, rows };
                });

                setServiceEditor(null);
                setSavedId(id);
                window.setTimeout(() => {
                  setSavedId((current) => current === id ? null : current);
                }, 1200);
                // Reload saved services and the annual summary.
                setReportReloadCount((count) => count + 1);
              }}
              editingDisabled={navigationDisabled}
              canEdit={canWrite}
              onEdit={(service) => {
                if (!canWrite) return;
                setMessage("");
                setExpandedIds((current) => new Set(current).add(serviceRowId(service)));
                setServiceEditor(service);
              }}
            />
          )
        )}
      </section>
    </div>
  );
}
