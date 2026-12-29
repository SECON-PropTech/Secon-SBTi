import {  useState, useEffect  } from "react";
import type { EnergyProductRow } from "../../types/energyConsumption";
import { formatNumber } from "../../utils/format";
import ProductRow from "./ProductRow"
import NewProductRow from "./NewProductRow";
import Tooltip from "./Tooltip";
import { ChevronsDown, CircleCheck, Info, TriangleAlert, Zap } from "lucide-react";
import type { EditField, NewProductDraft, ProductDraft } from "../../types/product";
import type { ProductGroup } from "../../types/soldProducts";
import {createDraft, draftToRequest, findDraftErrors, isDraftChanged } from "../../utils/productDraft"
import {
  createNewProductDraft, findNewProductErrors, isNewProductDraftTouched, needsSecondSave,
  newProductToLineRequest, newProductToRequest, newProductToUpdateRequest,
} from "../../utils/newProductDraft";

import ConfirmSaveDialog from "./ConfirmSaveDialog";
import { createProduct, updateProduct } from "../../Services/productService";
import { createMaterialLine } from "../../Services/materialLinesService";
import { getProductGroups } from "../../Services/soldProductsService";
import { useOpenRow } from "../../hooks/useOpenRow";
//Sold products table
//Click a row to show its details below it
// The chips on top can show only the products that need more data.

type Props = {
  products: EnergyProductRow[];
  total: number;
  year: number;
  isAdding: boolean;
  canWrite: boolean;
  onStopAdding: () => void;
  onSaved: () => void;
};

// A product uses energy when kWh per year is filled in and above 0
//0 kWh is a real answer, but it isnt energy
function usesEnergy(product: EnergyProductRow): boolean {
    return product.kwhPerYear !== null && product.kwhPerYear > 0;
}

function ProductTable({ products, total, year, isAdding, canWrite, onStopAdding, onSaved }: Props) {
    // The product in the address. Its row is open from the start.
    const [openProduct, setOpenProduct] = useOpenRow("product");
    //The ids of the rows that are open. Empty list = all rows close
    const[openIds, setOpenIds] = useState<string[] > (openProduct === null ? [] : [openProduct]);
    //which filter chip is active
    const [filter, setFilter] = useState<"all" | "todo" | "energy">("all");

    //The product groups for the dropdown
    const [groups, setGroups] = useState<ProductGroup[] > ([]);
    // The row being edited
    const [editingId, setEditingId] = useState<string | null>(null);
    const [draft, setDraft] = useState<ProductDraft | null>(null);
    const [focusField, setFocusField] = useState <EditField> ("kwhPerYear");
    
    // The values for a product that does not exist yet. Null when no new row is open.
    const [newDraft, setNewDraft] = useState<NewProductDraft | null>(null);

    //Was the row already open before we started editing? if not = close again afterwards
    const [wasOpen, setWasOpen] = useState(false);
    const [pending, setPending] = useState<{productId: string; field: EditField } | null>(null);

    // short messages after saving, green blink, confirmation and errors
    const [flashId, setFlashId] =useState<string | null>(null);
    const [failId, setFailId] = useState<string | null>(null);
    const [savedText, setSavedText] = useState<string | null>(null);
    const [saveError, setSaveError] = useState<string | null>(null);
    const [groupsError, setGroupsError] = useState<string | null >(null);
    
    // true while a save is on its way to the backend
    const[isSaving, setIsSaving] = useState(false)

    const [createdProductId, setCreatedProductId] = useState<string | null>(null);
    
    // True while the user is being asked what to do with a row they were editing
    // when they clicked + Lägg till produkt.
    const [askBeforeAdding, setAskBeforeAdding] = useState(false);

    //runs once when the table is shown
    useEffect(() => {
      getProductGroups().then((data) => {
        setGroups(data);
        setGroupsError(null);
      })
      .catch((error: Error) => {
        setGroups([]);
        setGroupsError(error.message);
      });
    }, []);
    
    
    // Products that lack something, products in the total and products that use energy
    const incompleteCount = products.filter((product) => product.missing.length > 0).length;
    const countedCount = products.filter((product) => product.activityKwh !== null).length;
    const energyCount = products.filter((product) => usesEnergy(product)).length;

    // a filter only kicks in when it has something to show
    const showIncomplete = filter === "todo" && incompleteCount > 0;
    const showEnergy = filter === "energy" && energyCount > 0;

    // the row being edited always stays otherwise it vanishes while you type in it
    let visibleProducts = products;
    if (showIncomplete) {
      visibleProducts = products.filter((product) =>
        product.missing.length > 0 || product.productId === editingId);
    } else if (showEnergy) {
      visibleProducts = products.filter((product) =>
        usesEnergy(product) || product.productId === editingId);
    }

    const allOpen = visibleProducts.every((product) => openIds.includes(product.productId))

    // the product being edited and wheter Saving changes should be possible
    const editingProduct = products.find((product) => product.productId === editingId) ?? null;
    const errors = draft ? findDraftErrors(draft) : {};
    const canSave = !isSaving && draft !== null && editingProduct !== null &&
    isDraftChanged(draft, editingProduct) && 
    Object.keys(errors).length === 0;

    // The new row needs a name, an article number and a quantity, so an untouched draft can
    // never be saved by mistake.
    const newErrors = newDraft ? findNewProductErrors(newDraft, year) : {};
    const canSaveNew = !isSaving && newDraft !== null && Object.keys(newErrors).length === 0;


    // The add button sits on the page, so this is where a row being edited is dealt with.
    // Unsaved changes are asked about first; anything else just closes
    // isSaving keeps the question from coming back while the answer is on its way
    const hasUnsavedEdit = draft !== null && editingProduct !== null && isDraftChanged(draft, editingProduct);

    if (isAdding && newDraft === null && !askBeforeAdding && !isSaving) {
      if (hasUnsavedEdit) {
        setAskBeforeAdding(true);
      } else {
        closeEdit();
        setNewDraft(createNewProductDraft(year));
        setSaveError(null);
      }
    }

    if (!isAdding && newDraft !== null) {
      setNewDraft(null);
      setCreatedProductId(null);
    }

    if (!isAdding && askBeforeAdding) {
      setAskBeforeAdding(false);
    }


    //open and closes one row
    function openRow(productId: string) {
      setOpenIds((current) => current.includes(productId) ? current : [...current, productId]);
    } 

    function closeRow(productId: string) {
      setOpenIds((current) => current.filter((openId) => openId !== productId))
    }
        
    //opens a closed table row or closes an open row
    function toggleRow(productId: string) {
        if (openIds.includes(productId)) {
          closeRow(productId)
          if (openProduct === productId) {
              setOpenProduct(null);
          }
      } else {
          openRow(productId)
          setOpenProduct(productId);
      }
    }

    //open every visible row or close them all if they're already open
    function toggleAll() {
      if (allOpen) {
        setOpenIds(editingId === null ? [] : [editingId]);
        setOpenProduct(null);
      } else {
        setOpenIds(visibleProducts.map((product) => product.productId));
      }
    }

    //starts editing a row
    function startEdit(product: EnergyProductRow, field: EditField) {
      setEditingId(product.productId);
      setDraft(createDraft(product));
      setFocusField(field);
      setWasOpen(openIds.includes(product.productId));
      setSaveError(null);
      openRow(product.productId);
    }
  
    //leaves editing mode and closes the row again if it was closed before
    function closeEdit() {
      if (editingId !== null && !wasOpen) {
        closeRow(editingId);
      }
      setEditingId(null);
      setDraft(null);
      setSaveError(null);
    }
  

    function requestEdit(product: EnergyProductRow, field: EditField) {
      //a new product is open: ask only when something has been filled in
      if (newDraft !== null) {
        if (isNewProductDraftTouched(newDraft, year)) {
          setPending({ productId: product.productId, field });
          return;
        }
        onStopAdding();
        closeEdit();
        startEdit(product, field);
        return;
      }

      if (editingId === product.productId) {
        setFocusField(field);
        return;
      }
      //unsaved changes in another row, ask first before moving on
      if (draft !== null && editingProduct !== null && isDraftChanged(draft, editingProduct)) {
        setPending({ productId: product.productId, field });
        return
      }
      closeEdit();
      startEdit(product, field);
    }
  
    //one field in the draft was changed
    function changeDraft(changes: Partial<ProductDraft>) {
      if (draft !== null) {
        setDraft({ ...draft, ...changes });
      }
    }
  
    function changeNewDraft(changes: Partial<NewProductDraft>) {
      if (newDraft !== null) {
        setNewDraft({ ...newDraft, ...changes });
      }
    }

    //opens the row the user clicked while another row was being saved
    function openNext(next: { productId: string; field: EditField } | null) {
      if (next === null) {
        return;
      }
      const nextProduct = products.find((product) => product.productId === next.productId);
      if (nextProduct) {
        startEdit(nextProduct, next.field);
      }
    }

    function showSaved(productId: string, text: string) {
      setFlashId(productId);
      setSavedText(text);
      window.setTimeout(() => setFlashId(null), 1200);
      window.setTimeout(() => setSavedText(null), 3000);
    }
    
    // The row blinks red and the message is shown right below it
    function showFailed(rowId: string, message: string) {
      setSaveError(message);
      setFailId(rowId);
      window.setTimeout(() => setFailId(null), 1200);
    }


    //sends the five fields to the backend. next = the row to edit afterwards
    function save(next: { productId: string; field: EditField } | null) {
      if (draft === null || editingProduct === null) {
        return;
      }
      const savedProduct = editingProduct;

      setIsSaving(true);
      setSaveError(null);

      updateProduct(savedProduct.productId, draftToRequest(draft))
        .then(() => {
          closeEdit();
          onSaved();
          openNext(next);
          showSaved(savedProduct.productId, savedProduct.name + " uppdaterad");
        })
        .catch((error: Error) => showFailed(savedProduct.productId, error.message))
        .finally(() => setIsSaving(false));
    }

    // Creates the product, then its first sale. The sale is what makes the product show up
    // in the table, and it is saved last on purpose: nothing after it can then fail and
    // claim it didn't go through, which would make a retry save it a second time.
    function saveNewProduct(next: { productId: string; field: EditField } | null) {
      if (newDraft === null) {
        return;
      }
      const savedDraft = newDraft;
      const retryId = createdProductId;

      setIsSaving(true);
      setSaveError(null);

      // Only the first attempt creates the product. After that it exists with the article
      // number taken so a second create would be refused and the user would be stuck
      const saveProduct: Promise<string> = retryId === null
        ? createProduct(newProductToRequest(savedDraft)).then((productId) => {
            setCreatedProductId(productId);
            return productId;
          })
        : Promise.resolve(retryId);

      saveProduct
        .then((productId) => {
          // Create stores the product as estimated and without a comment, so those two need
          // a second call. A retry always sends one, since anything but the name and the
          // article number can have been changed since the attempt that failed.
          const update = retryId !== null || needsSecondSave(savedDraft)
            ? updateProduct(productId, newProductToUpdateRequest(savedDraft))
            : Promise.resolve();

          return update
            .then(() => createMaterialLine(newProductToLineRequest(savedDraft, productId)))
            .then(() => productId)
            .catch((error: Error) => {
              // The product is saved but without a sale it isn't in the report and the
              // article number is taken, so closing the row here is a dead end.
              throw new Error("Produkten är skapad men saknar försäljning: " + error.message
                + " Spara igen, annars syns produkten inte i listan.");
            });
        })

        .then((productId) => {
          setCreatedProductId(null);
          onStopAdding();
          onSaved();
          openNext(next);
          showSaved(productId, savedDraft.name.trim() + " tillagd");
        })
        .catch((error: Error) => showFailed("new", error.message))

        .finally(() => setIsSaving(false));
    }



    return (
      <div>
        <div className="d-flex justify-content-between align-items-start gap-3 mb-2">
          <div>
  
            {/* Filter chips and how many products are part of the total */}
            <div className="d-flex flex-wrap align-items-center gap-2">
            <button
                type="button"
                className={filter === "all" ? "energy-chip energy-chip-active" : "energy-chip"}
                onClick={() => setFilter("all")}>
                Alla <span className="energy-chip-count">{products.length}</span>
              </button>

              {/* Hidden when every product is complete */}
              {incompleteCount > 0 && (
                <button
                  type="button"
                  className={showIncomplete ? "energy-chip energy-chip-warning" : "energy-chip"}
                  onClick={() => setFilter("todo")}>
                  <TriangleAlert size={16} className="energy-warning-icon" />
                  Behöver kompletteras <span className="energy-chip-count">{incompleteCount}</span>
                </button>
              )}

              {/* Hidden when no product uses energy */}
              {energyCount > 0 && (
                <button
                  type="button"
                  className={showEnergy ? "energy-chip energy-chip-active" : "energy-chip"}
                  onClick={() => setFilter("energy")}>
                  <Zap size={16} className="energy-zap-icon" />
                  Drar energi <span className="energy-chip-count">{energyCount}</span>
                </button>
              )}
  
              <span className="d-flex align-items-center gap-1 text-secondary">
                <CircleCheck size={16} className="text-success" />
                {countedCount} av {products.length} i totalen
              </span>
            </div>
          </div>
  
          {/* The arrow turns 180 degrees when every row is open */}
          <Tooltip text={allOpen ? "Fäll ihop alla" : "Fäll ut alla"}>
            <button
              type="button"
              aria-label={allOpen ? "Fäll ihop alla" : "Fäll ut alla"}
              aria-expanded={allOpen}
              className="energy-fold-button"
              onClick={toggleAll}>
              <ChevronsDown size={18} className="energy-fold-icon"/>
            </button>
          </Tooltip>

        </div>

            {/*Shown when the product groups couldnt be fetched */}
            {groupsError !== null && (
              <div className="alert alert-warning py-2"> {groupsError}</div>
            )}

          {/* table-responsive lets the table scroll sideways on small screens */}
          <div className="table-responsive">
            <table className="table align-middle mb-0">
              {/*energy-table-header makes all header cells blue (EnergyConsumption.css)*/}
              <thead className="energy-table-header">
                <tr>
                  <th className="energy-chevron-cell"></th>
                  <th>Produkt</th>
                  <th>Produktgrupp</th>
                  <th className="text-end">Totalt antal</th>
                  <th className="text-end">
                    Totalt kWh{" "}
                    <Tooltip text="Antal sålda × kWh per år × livslängd">
                      <Info size={14}/>
                    </Tooltip>
                  </th>
                  <th className="text-end">Åtgärder</th>
                </tr>
              </thead>
    
              <tbody>
              {/* The new product sits on top above every filter */}
                {newDraft !== null && (
                  <NewProductRow
                  draft={newDraft}
                  errors={newErrors}
                  groups={groups}
                  canSave={canSaveNew}
                  isCreated={createdProductId !== null}
                  isFailing={failId === "new"}
                  saveError={saveError}
                  year={year}
                  onChange={changeNewDraft}
                  onSave={() => saveNewProduct(null)}
                  onCancel={onStopAdding}/>

                )}

                {visibleProducts.map((product) => (
                  <ProductRow
                    key={product.productId}
                    product={product}
                    isOpen={openIds.includes(product.productId)}
                    onToggle={() => {
                      //a row being edited shouldnt close when you click it
                      if (editingId !== product.productId) {
                        toggleRow(product.productId);
                      }
                    }}
                    draft={editingId === product.productId ? draft : null}
                    errors={errors}
                    focusField={focusField}
                    groups={groups}
                    canSave={canSave}
                    isFlashing={flashId === product.productId}
                    isFailing={failId === product.productId}
                    saveError={editingId === product.productId ? saveError : null}
                    canWrite={canWrite}
                    year={year}
                    onSaved={onSaved}
                    onEdit={(field) => requestEdit(product, field)}
                    onChange={changeDraft}
                    onSave={() => save(null)}
                    onCancel={closeEdit}/>
                ))}              
              </tbody>
    
          <tfoot>
            <tr className="fw-bold">
              <td></td>
              <td colSpan={3}>Totalt</td>
              <td className="text-end">
              {countedCount < products.length && (  
                <Tooltip text={"Beräknat på " + countedCount + " av " + products.length + " produkter"}>
                  <Info size={16} className="text-secondary"/>
                </Tooltip>
              )}{" "}
                {formatNumber(total)}
              </td>
              <td></td>
            </tr>
          </tfoot>
        </table>
      </div>

      {/* Asks what to do when another pencil is clicked while a new product is filled in */}
      {pending !== null && newDraft !== null && (
        <ConfirmSaveDialog
          productName={newDraft.name.trim() === "" ? "den nya produkten" : newDraft.name.trim()}
          canSave={canSaveNew}
          onKeepEditing={() => setPending(null)}
          onDiscard={() => {
            const next = pending;
            setPending(null);
            onStopAdding();
            closeEdit();
            openNext(next);
          }}
          onSave={() => {
            const next = pending;
            setPending(null);
            saveNewProduct(next);
          }}/>
      )}

      {/* Asks what to do when another pencil/edit button is clicked with unsaved changes */}
      {pending !== null && newDraft === null && editingProduct !== null && (
        <ConfirmSaveDialog
          productName={editingProduct.name}
          canSave={canSave}
          onKeepEditing={() => setPending(null)}
          onDiscard={() => {
            const next = pending;
            setPending(null);
            closeEdit();
            openNext(next);
          }}
          onSave={() => {
            const next = pending;
            setPending(null);
            save(next);
          }}/>
      )}

      {/* Asks what to do when + Lägg till produkt is clicked with unsaved changes in a row */}
      {askBeforeAdding && editingProduct !== null && (
        <ConfirmSaveDialog
          productName={editingProduct.name}
          canSave={canSave}
          onKeepEditing={() => {
            setAskBeforeAdding(false);
            onStopAdding();
          }}
          onDiscard={() => {
            setAskBeforeAdding(false);
            closeEdit();
          }}
          onSave={() => {
            setAskBeforeAdding(false);
            save(null);
          }}/>
      )}


      {/* Short confirmation after saving*/}
      {savedText !== null && (
        <div className="energy-saved-toast">
          <CircleCheck size={16}/> {savedText}
        </div>
      )}
    </div>
  );
}

export default ProductTable;