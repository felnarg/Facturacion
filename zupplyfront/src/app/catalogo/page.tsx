"use client";

import { useEffect, useState, useRef } from "react";
import { apiRequest } from "@/lib/api";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import { useModalKeyboard } from "@/hooks/useModalKeyboard";
import { formatColombiaDateTime } from "@/lib/colombiaDate";

type Product = {
  id: string;
  name: string;
  description: string;
  price: number;
  supplierProductCode: number;
  internalProductCode: number;
  barcode?: string;
  salePercentage: number;
  consumptionTaxPercentage: number;
  wholesaleSalePercentage: number;
  specialSalePercentage: number;
  iva: number;
  ibuaPercentage: number;
  icuiPercentage: number;
  volumeMl: number;
  sugarGramsPer100Ml: number;
  isIncbExempt?: boolean;
  createdAt: string;
  updatedAt: string;
};

type ProductHistoryChange = {
  field: string;
  oldValue: string;
  newValue: string;
};

type ProductHistoryEntry = {
  id: string;
  action: string;
  changedBy: string;
  changedAtUtc: string;
  changes: ProductHistoryChange[];
};

const emptyForm = {
  name: "",
  description: "",
  price: "",
  supplierProductCode: "",
  internalProductCode: "",
  barcode: "",
  salePercentage: "",
  consumptionTaxPercentage: "",
  wholesaleSalePercentage: "",
  specialSalePercentage: "",
  iva: "",
  ibuaPercentage: "",
  icuiPercentage: "",
  volumeMl: "",
  sugarGramsPer100Ml: "",
  isIncbExempt: false,
};


function safeNumber(value: string | number | undefined | null, defaultValue = 0): number {
  if (value === null || value === undefined || value === "") return defaultValue;
  const num = Number(value);
  return isNaN(num) ? defaultValue : num;
}

export default function CatalogoPage() {
  const { user } = useAuth();
  const [products, setProducts] = useState<Product[]>([]);
  const [form, setForm] = useState({ ...emptyForm });
  const [editing, setEditing] = useState<Product | null>(null);
  const [error, setError] = useState("");
  const [searchModalOpen, setSearchModalOpen] = useState(false);
  const [searchTerm, setSearchTerm] = useState("");
  const [searchResults, setSearchResults] = useState<Product[]>([]);
  const [selectedResultIndex, setSelectedResultIndex] = useState(-1);
  const [historyProduct, setHistoryProduct] = useState<Product | null>(null);
  const [historyEntries, setHistoryEntries] = useState<ProductHistoryEntry[]>([]);
  const [historyError, setHistoryError] = useState("");

  // Refs for focus management
  const nameInputRef = useRef<HTMLInputElement>(null);

  // Keyboard handling for modal
  useModalKeyboard({
    isOpen: searchModalOpen,
    onClose: () => {
      setSearchModalOpen(false);
      setSearchTerm("");
      setSelectedResultIndex(-1);
    },
    returnFocusRef: nameInputRef,
  });

  useModalKeyboard({
    isOpen: Boolean(historyProduct),
    onClose: () => {
      setHistoryProduct(null);
      setHistoryEntries([]);
      setHistoryError("");
    },
    returnFocusRef: nameInputRef,
  });

  const loadProducts = async () => {
    const data = await apiRequest<Product[]>(
      "/api/catalog/products",
      undefined,
      user.token
    );
    setProducts(data);
  };

  const searchProducts = async (term: string) => {
    if (!term.trim()) {
      setSearchResults([]);
      return;
    }

    const data = await apiRequest<Product[]>(
      `/api/catalog/products?search=${encodeURIComponent(term)}`,
      undefined,
      user.token
    );
    setSearchResults(data);
  };

  useEffect(() => {
    loadProducts().catch((err) =>
      setError(err instanceof Error ? err.message : "Error cargando productos")
    );
  }, [user.token]);

  const openHistory = async (product: Product) => {
    setHistoryProduct(product);
    setHistoryError("");
    setHistoryEntries([]);
    try {
      const entries = await apiRequest<ProductHistoryEntry[]>(
        `/api/catalog/products/${product.id}/history`,
        undefined,
        user.token
      );
      setHistoryEntries(entries);
    } catch (err) {
      setHistoryError(err instanceof Error ? err.message : "Error cargando historial");
    }
  };

  // Global Enter listener
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      // If modal is open, let it behave normally (or handle search there)
      if (searchModalOpen || historyProduct) return;

      // Check if the key is Enter
      if (e.key === "Enter") {
        // We only want to open if the user isn't typing in a form field that might need Enter,
        // although the user requested "when I press enter, open search".
        // To prevent interfering with buttons or other Enter actions, we might check activeElement.
        // However, standard form 'Enter' usually submits. The user wants to OVERRIDE specific workflow. "despliegue un pop up"
        // Let's compromise: If focus is NOT on a button/input, OR if it IS but we want to intercept.
        // Given the request "presione enter se despliegue un pop up", it sounds like a hotkey.
        // I'll prevent default to avoid submission if it was going to happen, and open the modal.
        e.preventDefault();
        setSearchModalOpen(true);
      }
    };

    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [searchModalOpen, historyProduct]);

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError("");

    // Explicitly construct payload with safe number conversion
    // Matching CreateProductRequest.cs properties (camelCase for JSON)
    const payload = {
      name: form.name,
      description: form.description,
      price: safeNumber(form.price),
      supplierProductCode: parseInt(String(form.supplierProductCode || 0), 10), // Ensure integer
      internalProductCode: parseInt(String(form.internalProductCode || 0), 10), // Ensure integer
      barcode: form.barcode.trim(),
      salePercentage: safeNumber(form.salePercentage),
      consumptionTaxPercentage: safeNumber(form.consumptionTaxPercentage),
      wholesaleSalePercentage: safeNumber(form.wholesaleSalePercentage),
      specialSalePercentage: safeNumber(form.specialSalePercentage),
      iva: safeNumber(form.iva),
      ibuaPercentage: safeNumber(form.ibuaPercentage),
      icuiPercentage: safeNumber(form.icuiPercentage),
      volumeMl: safeNumber(form.volumeMl),
      sugarGramsPer100Ml: safeNumber(form.sugarGramsPer100Ml),
      isIncbExempt: Boolean(form.isIncbExempt),
    };

    try {
      if (editing) {
        await apiRequest<Product>(
          `/api/catalog/products/${editing.id}`,
          {
            method: "PUT",
            body: JSON.stringify(payload),
          },
          user.token
        );
        setEditing(null);
      } else {
        await apiRequest<Product>(
          "/api/catalog/products",
          {
            method: "POST",
            body: JSON.stringify(payload),
          },
          user.token
        );
      }

      setForm({ ...emptyForm });
      await loadProducts();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error guardando producto");
    }
  };


  const handleEdit = (product: Product) => {
    setEditing(product);
    setForm({
      name: product.name,
      description: product.description,
      price: String(product.price),
      supplierProductCode: String(product.supplierProductCode),
      internalProductCode: String(product.internalProductCode),
      barcode: product.barcode ?? "",
      salePercentage: String(product.salePercentage),
      consumptionTaxPercentage: String(product.consumptionTaxPercentage),
      wholesaleSalePercentage: String(product.wholesaleSalePercentage),
      specialSalePercentage: String(product.specialSalePercentage),
      iva: String(product.iva),
      ibuaPercentage: String(product.ibuaPercentage ?? 0),
      icuiPercentage: String(product.icuiPercentage ?? 0),
      volumeMl: String(product.volumeMl ?? 0),
      sugarGramsPer100Ml: String(product.sugarGramsPer100Ml ?? 0),
      isIncbExempt: Boolean(product.isIncbExempt),
    });
  };

  const handleDelete = async (id: string) => {
    if (!confirm("¿Seguro que deseas eliminar este producto?")) {
      return;
    }

    try {
      await apiRequest(
        `/api/catalog/products/${id}`,
        { method: "DELETE" },
        user.token
      );
      // Reset form if we were editing the deleted item
      if (editing?.id === id) {
        setEditing(null);
        setForm({ ...emptyForm });
      }
      await loadProducts();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error eliminando producto");
    }
  };

  return (
    <Protected module="catalogo">
      <div className="space-y-6">
        <header className="page-header">
          <h2 className="text-xl font-semibold text-slate-900">Catálogo</h2>
          <p className="text-sm text-slate-600">
            Crear, editar y eliminar productos.
          </p>
        </header>

        <form
          onSubmit={handleSubmit}
          className="dev-block-container grid gap-3 rounded-xl bg-white p-4 shadow-sm md:grid-cols-2"
        >
          <DevBlockHeader label="tomillo" />

          {/* 1. Nombre */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">Nombre</label>
            <input
              data-page-search
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              value={form.name}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, name: event.target.value }))
              }
              required
            />
          </div>

          {/* 2. Codigo interno */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">Código interno</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              value={form.internalProductCode}
              onChange={(event) =>
                setForm((prev) => ({
                  ...prev,
                  internalProductCode: event.target.value,
                }))
              }
              required
            />
          </div>

          {/* 3. Codigo de barras */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">Código de barras</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              value={form.barcode}
              onChange={(event) =>
                setForm((prev) => ({
                  ...prev,
                  barcode: event.target.value,
                }))
              }
            />
          </div>

          {/* 4. Codigo producto */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">Código de proveedor</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              value={form.supplierProductCode}
              onChange={(event) =>
                setForm((prev) => ({
                  ...prev,
                  supplierProductCode: event.target.value,
                }))
              }
              required
            />
          </div>



          {/* 5. Precio */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">Precio</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              value={form.price}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, price: event.target.value }))
              }
              required
            />
          </div>

          {/* 6. imp consumo */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">% Imp. Consumo</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              min={0}
              max={100}
              value={form.consumptionTaxPercentage}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, consumptionTaxPercentage: event.target.value }))
              }
              required
            />
          </div>

          {/* 7. iva */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">% IVA</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              min={0}
              max={100}
              value={form.iva}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, iva: event.target.value }))
              }
              required
            />
          </div>

          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">Volumen (ml)</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              min={0}
              value={form.volumeMl}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, volumeMl: event.target.value }))
              }
            />
            <p className="text-[11px] text-zinc-600">IBUA 2027 se liquida por cada 100 ml. Si el volumen es 0, el impuesto es $0.</p>
          </div>

          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">Azúcar (g / 100 ml)</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              min={0}
              value={form.sugarGramsPer100Ml}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, sugarGramsPer100Ml: event.target.value }))
              }
            />
            <p className="text-[11px] text-zinc-600">Menos de 5 g: $0. De 5 g a menos de 9 g: $42 / 100 ml. 9 g o más: $73 / 100 ml.</p>
          </div>

          <div className="flex flex-col gap-1 md:col-span-2">
            <label className="flex items-center gap-2 text-sm text-zinc-800">
              <input
                type="checkbox"
                checked={Boolean(form.isIncbExempt)}
                onChange={(event) =>
                  setForm((prev) => ({ ...prev, isIncbExempt: event.target.checked }))
                }
              />
              Exenta de INCB
            </label>
            <p className="text-[11px] text-zinc-600">
              Exenta de INCB Art. 512-16 ET: reutilizable certificada ANLA o biodegradable certificada.
            </p>
          </div>

          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">% ICUI (35)</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              min={0}
              max={100}
              value={form.icuiPercentage}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, icuiPercentage: event.target.value }))
              }
            />
            <p className="text-[11px] text-zinc-600">
              El ICUI del 20 % aplica a productores e importadores. En reventa al detal el valor por defecto es 0 %.
            </p>
          </div>

          {/* 8. % venta */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">% Venta</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              min={0}
              max={100}
              value={form.salePercentage}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, salePercentage: event.target.value }))
              }
              required
            />
          </div>

          {/* 9. % venta mayor */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">% Venta Mayor</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              min={0}
              max={100}
              value={form.wholesaleSalePercentage}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, wholesaleSalePercentage: event.target.value }))
              }
              required
            />
          </div>

          {/* 10. % venta especial */}
          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">% Venta Especial</label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              type="number"
              min={0}
              max={100}
              value={form.specialSalePercentage}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, specialSalePercentage: event.target.value }))
              }
              required
            />
          </div>

          {/* 11. Descripción */}
          <div className="flex flex-col gap-1 md:col-span-2">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">Descripción</label>
            <textarea
              className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              rows={3}
              value={form.description}
              onChange={(event) =>
                setForm((prev) => ({ ...prev, description: event.target.value }))
              }
            />
          </div>

          <div className="md:col-span-2 flex items-center gap-3">
            <button type="submit" className="btn-primary">
              {editing ? "Actualizar" : "Crear"}
            </button>
            {editing && (
              <>
                <button
                  type="button"
                  onClick={() => handleDelete(editing.id)}
                  className="rounded-md bg-rose-50 px-4 py-2 text-sm font-medium text-rose-600 hover:bg-rose-100"
                >
                  Eliminar
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setEditing(null);
                    setForm({ ...emptyForm });
                  }}
                  className="btn-secondary"
                >
                  Cancelar
                </button>
              </>
            )}
          </div>
          {error && (
            <p className="md:col-span-2 text-sm text-rose-600">{error}</p>
          )}
        </form>

        <div className="dev-block-container overflow-hidden rounded-xl border border-zinc-200 bg-white">
          <table className="w-full text-sm">
            <thead className="bg-zinc-50 text-left text-xs uppercase text-zinc-500">
              <tr>
                <th className="px-4 py-3">Producto</th>
                <th className="px-4 py-3">Código interno</th>
                <th className="px-4 py-3">Código de barras</th>
                <th className="px-4 py-3">Precio</th>
                <th className="px-4 py-3"></th>
              </tr>
            </thead>
            <tbody>
              {products.map((product) => (
                <tr key={product.id} className="border-t border-zinc-100">
                  <td className="px-4 py-3 font-medium text-zinc-900">{product.name}</td>
                  <td className="px-4 py-3">{product.internalProductCode}</td>
                  <td className="px-4 py-3">{product.barcode || "—"}</td>
                  <td className="px-4 py-3">{product.price.toFixed(2)}</td>
                  <td className="px-4 py-3 text-right">
                    <button
                      type="button"
                      className="mr-2 text-xs text-blue-600"
                      onClick={() => handleEdit(product)}
                    >
                      Editar
                    </button>
                    <button
                      type="button"
                      className="text-xs text-blue-600"
                      onClick={() => {
                        void openHistory(product);
                      }}
                    >
                      Historial
                    </button>
                  </td>
                </tr>
              ))}
              {products.length === 0 && (
                <tr>
                  <td colSpan={5} className="px-4 py-6 text-center text-sm text-zinc-500">
                    No hay productos registrados.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>



        {searchModalOpen && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
            <div className="dev-block-container w-full max-w-3xl rounded-xl bg-white p-4 shadow-lg">
              <DevBlockHeader label="ambar" />
              <div className="flex items-center justify-between">
                <h3 className="text-sm font-semibold text-zinc-800">
                  Buscar producto
                </h3>
                <button
                  onClick={() => setSearchModalOpen(false)}
                  className="btn-secondary text-xs"
                >
                  Cerrar
                </button>
              </div>

              <div className="mt-3">
                <input
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                  placeholder="Busca por nombre, código interno, código de barras o descripción"
                  value={searchTerm}
                  autoFocus
                  onChange={(event) => {
                    const value = event.target.value;
                    setSearchTerm(value);
                    setSelectedResultIndex(-1);
                    searchProducts(value).catch(() => { });
                  }}
                  onKeyDown={(e) => {
                    if (e.key === "ArrowDown" || (e.key === "Tab" && !e.shiftKey)) {
                      e.preventDefault();
                      setSelectedResultIndex((prev) =>
                        prev < searchResults.length - 1 ? prev + 1 : 0
                      );
                    } else if (e.key === "ArrowUp" || (e.key === "Tab" && e.shiftKey)) {
                      e.preventDefault();
                      setSelectedResultIndex((prev) =>
                        prev > 0 ? prev - 1 : searchResults.length - 1
                      );
                    } else if (e.key === "Enter" && selectedResultIndex >= 0) {
                      e.preventDefault();
                      const product = searchResults[selectedResultIndex];
                      if (product) {
                        setForm({
                          name: product.name,
                          description: product.description,
                          price: String(product.price),
                          salePercentage: String(product.salePercentage),
                          consumptionTaxPercentage: String(product.consumptionTaxPercentage),
                          wholesaleSalePercentage: String(product.wholesaleSalePercentage),
                          specialSalePercentage: String(product.specialSalePercentage),
                          iva: String(product.iva),
                          ibuaPercentage: String(product.ibuaPercentage ?? 0),
                          icuiPercentage: String(product.icuiPercentage ?? 0),
                          volumeMl: String(product.volumeMl ?? 0),
                          sugarGramsPer100Ml: String(product.sugarGramsPer100Ml ?? 0),
                          isIncbExempt: Boolean(product.isIncbExempt),
                          supplierProductCode: String(product.supplierProductCode),
                          internalProductCode: String(product.internalProductCode),
                          barcode: product.barcode ?? "",
                        });
                        setEditing(product);
                        setSearchModalOpen(false);
                        setSearchTerm("");
                        setSearchResults([]);
                        setSelectedResultIndex(-1);
                        setTimeout(() => nameInputRef.current?.focus(), 0);
                      }
                    }
                  }}
                />
              </div>

              <div className="mt-4 max-h-72 overflow-auto rounded-md border border-zinc-100">
                {searchResults.map((product, index) => (
                  <button
                    key={product.id}
                    onClick={() => {
                      setForm({
                        name: product.name,
                        description: product.description,
                        price: String(product.price),
                        salePercentage: String(product.salePercentage),
                        consumptionTaxPercentage: String(product.consumptionTaxPercentage),
                        wholesaleSalePercentage: String(product.wholesaleSalePercentage),
                        specialSalePercentage: String(product.specialSalePercentage),
                        iva: String(product.iva),
                        ibuaPercentage: String(product.ibuaPercentage ?? 0),
                        icuiPercentage: String(product.icuiPercentage ?? 0),
                        volumeMl: String(product.volumeMl ?? 0),
                        sugarGramsPer100Ml: String(product.sugarGramsPer100Ml ?? 0),
                        isIncbExempt: Boolean(product.isIncbExempt),
                        supplierProductCode: String(product.supplierProductCode),
                        internalProductCode: String(product.internalProductCode),
                        barcode: product.barcode ?? "",
                      });
                      setEditing(product);
                      setSearchModalOpen(false);
                      setSearchTerm("");
                      setSearchResults([]);
                      setSelectedResultIndex(-1);
                      setTimeout(() => nameInputRef.current?.focus(), 0);
                    }}
                    className={`flex w-full flex-col gap-1 border-b border-zinc-100 px-3 py-3 text-left text-sm hover:bg-zinc-50 ${index === selectedResultIndex ? "bg-zinc-100" : ""}`}
                  >
                    <span className="font-medium text-zinc-900">
                      {product.name}
                    </span>
                    <span className="text-xs text-zinc-500">
                      Interno: {product.internalProductCode} · Barras: {product.barcode || "—"} · Proveedor:{" "}
                      {product.supplierProductCode}
                    </span>
                    <span className="text-xs text-zinc-400">
                      {product.description}
                    </span>
                  </button>
                ))}
                {searchResults.length === 0 && (
                  <div className="px-3 py-6 text-center text-xs text-zinc-500">
                    No hay resultados.
                  </div>
                )}
              </div>
            </div>
          </div>
        )}

        {historyProduct && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
            <div className="dev-block-container w-full max-w-3xl rounded-xl bg-white p-4 shadow-lg">
              <div className="flex items-center justify-between gap-3">
                <div>
                  <h3 className="text-sm font-semibold text-zinc-800">
                    Historial de {historyProduct.name}
                  </h3>
                  <p className="text-xs text-zinc-600">Cambios inmutables en hora de Colombia</p>
                </div>
                <button
                  type="button"
                  className="btn-secondary text-xs"
                  onClick={() => {
                    setHistoryProduct(null);
                    setHistoryEntries([]);
                    setHistoryError("");
                  }}
                >
                  Cerrar
                </button>
              </div>
              {historyError && <p className="mt-3 text-sm text-rose-600">{historyError}</p>}
              <div className="mt-4 max-h-80 overflow-auto rounded-md border border-zinc-100">
                {historyEntries.map((entry) => (
                  <div key={entry.id} className="border-b border-zinc-100 px-3 py-3 text-sm">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <span className="font-medium text-zinc-900">{entry.action}</span>
                      <span className="text-xs text-zinc-600">
                        {formatColombiaDateTime(entry.changedAtUtc)}
                      </span>
                    </div>
                    <p className="mt-1 text-xs text-zinc-600">Por {entry.changedBy || "sistema"}</p>
                    <ul className="mt-2 space-y-1 text-xs text-zinc-700">
                      {entry.changes.map((change, index) => (
                        <li key={`${entry.id}-${change.field}-${index}`}>
                          {change.field}: {change.oldValue || "—"} → {change.newValue || "—"}
                        </li>
                      ))}
                    </ul>
                  </div>
                ))}
                {historyEntries.length === 0 && !historyError && (
                  <div className="px-3 py-6 text-center text-xs text-zinc-500">
                    No hay modificaciones registradas.
                  </div>
                )}
              </div>
            </div>
          </div>
        )}
      </div>
    </Protected>
  );
}
