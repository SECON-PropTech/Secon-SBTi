import { useEffect, useState } from "react";

import { getSoldProducts, getAllProductMaterials } from "../Services/soldProductsService";

import type { SoldProducts, ProductMaterials, ProductMaterial, } from "../types/soldProducts";


import Table from "../components/Scope312/Table";
import YearPicker from "../components/Scope311/YearPicker";
import "../components/Scope311/EnergyConsumption.css";
import "../components/Scope312/Scope312.css";
import AtmozScope312ExportPanel from "../components/Scope312/AtmozScope312ExportPanel";
// Months for filtering the report.
const months = [
    { value: "all", label: "Hela året" },
    { value: "01", label: "Januari" },
    { value: "02", label: "Februari" },
    { value: "03", label: "Mars" },
    { value: "04", label: "April" },
    { value: "05", label: "Maj" },
    { value: "06", label: "Juni" },
    { value: "07", label: "Juli" },
    { value: "08", label: "Augusti" },
    { value: "09", label: "September" },
    { value: "10", label: "Oktober" },
    { value: "11", label: "November" },
    { value: "12", label: "December" },
];

//Homepage displays sold products and their data in a table, and handles the year and month filters.
function Scope312HomePage() {
  // Start with the current calendar year.
  const [year, setYear] = useState(new Date().getFullYear());

  const [selectedMonth, setSelectedMonth] = useState("all");
  // Store products and their registered materials.
  const [products, setProducts] = useState<SoldProducts[]>([]);

  const [productMaterials, setProductMaterials] = useState<ProductMaterials[]>([]);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
    
  // Fetch products and materials when the page opens.
  useEffect(() => {
      let active = true;

      async function loadData() {
    try {
        setLoading(true);
        setError(null);

        const [fetchedProducts, fetchedMaterials] = await Promise.all([
            getSoldProducts(),
            getAllProductMaterials(),
        ]);

        if (!active) return;

        setProducts(fetchedProducts);
        setProductMaterials(fetchedMaterials);
    } catch (error: unknown) {
        if (active) {
            setError(
                error instanceof Error
                    ? error.message
                    : "Kunde inte hämta produktdata. Kontrollera backend och databasen."
            );
        }
    } finally {
        if (active) setLoading(false);
    }
}

      loadData();

      return () => { active = false;
      };
  }, []);

    // Update the selected reporting year.
    function handleYearChange(newYear: number) {
        setYear(newYear);
    }

    // Updates the product group after a successful save.
    function handleProductGroupUpdated(
        productId: string,
        groupId: string,
        groupName: string
    ) {
        setProducts((previous) =>
            previous.map((product) =>
                product.id === productId
                    ? { ...product, groupId, groupName }
                    : product
            )
        );
    }

    // Updates the material weight after a successful save.
    function handleMaterialUpdated(
        productId: string,
        materialId: string,
        weightKg: number
    ) {
        setProductMaterials((previous) =>
            previous.map((product) =>
                product.productId === productId
                    ? {
                        ...product,
                        materials: product.materials.map((material) =>
                            material.materialId === materialId
                                ? { ...material, weightKg }
                                : material
                        ),
                    }
                    : product
            )
        );
    }

    // Adds the new material after a successful save.
    function handleMaterialAdded(
        productId: string,
        material: ProductMaterial
    ) {
        const product = products.find(
            (product) => product.id === productId
        );

        if (!product) return;

        setProductMaterials((previous) => {
            const existingProduct = previous.find(
                (item) => item.productId === productId
            );

            // Add the material to an existing product.
            if (existingProduct) {
                return previous.map((item) =>
                    item.productId === productId
                        ? {
                            ...item,
                            materials: [
                                ...item.materials.filter(
                                    (existingMaterial) =>
                                        existingMaterial.materialId !== material.materialId
                                ),
                                material,
                            ],
                        }
                        : item
                );
            }

            // Create a material record for a product without materials.
            return [
                ...previous,
                {
                    productId: product.id,
                    productName: product.name,
                    articleNo: product.articleNo,
                    materials: [material],
                },
            ];
        });
    }

    // Removes the material after a successful deletion.
    function handleMaterialDeleted(productId: string, materialId: string) {
        setProductMaterials((previous) =>
            previous.map((product) =>
                product.productId === productId
                    ? {
                        ...product,
                        materials: product.materials.filter(
                            (material) =>
                                material.materialId !== materialId
                        ),
                    }
                    : product
            )
        );
    }

    // Decides what to display while loading, on error or when no products exist.
    let content;

    if (loading) {
        content = <section className="energy-box">Hämtar data...</section>;
    } else if (error) {
        content = <div className="alert alert-danger">{error}</div>;
    } else if (products.length === 0) {
        content = <section className="energy-box">Inga produkter hittades.</section>;
    } else {
        content = (
            <section className="energy-box">
                <Table
                    products={products}
                    productMaterials={productMaterials}
                    onMaterialUpdated={handleMaterialUpdated}
                    onMaterialAdded={handleMaterialAdded}
                    onMaterialDeleted={handleMaterialDeleted}
                    year={year}
                    selectedMonth={selectedMonth}
                    onProductGroupUpdated={handleProductGroupUpdated}    
                />
            </section>
        );
    }

  return (
      <div className="energy-page scope312">
          <div className="d-flex justify-content-between align-items-start mb-4">
              <div>
                  <p className="text-uppercase small text-secondary mb-1">Produktrapport</p>
                  <h1 className="fs-2 my-1">Slutbehandling av sålda produkter</h1>
                  <p>En översikt över sålda produkter, deras material och hantering vid livslängdens slut.</p>
                  <p>Rapportperiod: {year}-{selectedMonth === "all" ? "01" : selectedMonth}-01 – {year}-{selectedMonth === "all" ? "12-31" : `${selectedMonth}-${new Date(year, Number(selectedMonth), 0).getDate()}`}</p>
              </div>

              <div>
                  <label htmlFor="year-filter" className="form-label">År</label>
                  <YearPicker year={year} onChange={handleYearChange} />
              </div>
          </div>

          {/* Filter products by month or show the entire year. */}
          <div className="mb-3">
              <label htmlFor="month-filter" className="form-label">Visa period</label>

              <select id="month-filter" className="form-select" value={selectedMonth} onChange={(event) =>
                      setSelectedMonth(event.target.value)
                  }
              >
                  {months.map((month) => (
                      <option key={month.value} value={month.value}>
                          {month.label}
                      </option>
                  ))}
              </select>
          </div>
                    <AtmozScope312ExportPanel key={year} year={year} />


          {content}
      </div>
  );
}

export default Scope312HomePage;
