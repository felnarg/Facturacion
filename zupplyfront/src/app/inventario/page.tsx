"use client";

import { useEffect, useState, useRef } from "react";
import { apiRequest } from "@/lib/api";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import { useModalKeyboard } from "@/hooks/useModalKeyboard";
import { formatColombiaDateTime } from "@/lib/colombiaDate";
import { computePhysicalStockAdjustment } from "@/lib/inventoryAdjust";

type Stock = {
  productId: string;
  quantity: number;
  createdAt: string;
  updatedAt: string;
};

type Product = {
  id: string;
  name: string;
  description: string;
  price: number;
  supplierProductCode: number;
  internalProductCode: number;
  salePercentage: number;
  consumptionTaxPercentage: number;
  wholesaleSalePercentage: number;
  specialSalePercentage: number;
  iva: number;
  createdAt: string;
};

type StockWithProduct = Stock & {
  productName?: string;
};

type StockMovement = {
  id: string;
  productId: string;
  movementType: string;
  referenceType: string;
  referenceId?: string | null;
  quantityDelta: number;
  unitCost: number;
  balanceAfter: number;
  notes: string;
  createdAtUtc: string;
};

export default function InventarioPage() {
  const { user } = useAuth();
  const [stocks, setStocks] = useState<StockWithProduct[]>([]);
  const [products, setProducts] = useState<Product[]>([]);
  const [productId, setProductId] = useState("");
  const [productName, setProductName] = useState("");
  const [currentStock, setCurrentStock] = useState<number | null>(null);
  const [physicalStock, setPhysicalStock] = useState("");
  const [error, setError] = useState("");
  const [productModalOpen, setProductModalOpen] = useState(false);
  const [productSearch, setProductSearch] = useState("");
  const [selectedResultIndex, setSelectedResultIndex] = useState(-1);
  const [movements, setMovements] = useState<StockMovement[]>([]);
  const [movementProductId, setMovementProductId] = useState("");
  const [movementFrom, setMovementFrom] = useState("");
  const [movementTo, setMovementTo] = useState("");

  const productNameInputRef = useRef<HTMLInputElement>(null);
  const searchInputRef = useRef<HTMLInputElement>(null);

  // Keyboard handling for modal
  useModalKeyboard({
    isOpen: productModalOpen,
    onClose: () => {
      setProductModalOpen(false);
      setProductSearch("");
      setSelectedResultIndex(-1);
    },
    returnFocusRef: productNameInputRef,
  });

  const loadStocks = async () => {
    const [data, catalog] = await Promise.all([
      apiRequest<Stock[]>("/api/inventory/stocks", undefined, user.token),
      apiRequest<Product[]>("/api/catalog/products", undefined, user.token).catch(
        () => [] as Product[]
      ),
    ]);

    const productsById = new Map(catalog.map((product) => [product.id, product]));
    const stocksWithNames = data.map((stock) => ({
      ...stock,
      productName: productsById.get(stock.productId)?.name ?? "Producto desconocido",
    }));

    setStocks(stocksWithNames);
  };

  const loadMovements = async () => {
    const params = new URLSearchParams();
    if (movementProductId) params.set("productId", movementProductId);
    if (movementFrom) params.set("from", new Date(movementFrom).toISOString());
    if (movementTo) params.set("to", new Date(`${movementTo}T23:59:59`).toISOString());
    params.set("limit", "100");
    const data = await apiRequest<StockMovement[]>(
      `/api/inventory/movements?${params.toString()}`,
      undefined,
      user.token
    );
    setMovements(data);
  };

  const loadProducts = async (search?: string) => {
    const query = search ? `?search=${encodeURIComponent(search)}` : "";
    const data = await apiRequest<Product[]>(
      `/api/catalog/products${query}`,
      undefined,
      user.token
    );
    setProducts(data);
  };

  useEffect(() => {
    loadStocks().catch((err) =>
      setError(err instanceof Error ? err.message : "Error cargando stock")
    );
    loadMovements().catch(() => setMovements([]));
  }, []);

  useEffect(() => {
    if (!productModalOpen) {
      return;
    }

    const handler = setTimeout(() => {
      loadProducts(productSearch).catch((err) =>
        setError(
          err instanceof Error ? err.message : "Error filtrando productos"
        )
      );
    }, 250);

    return () => clearTimeout(handler);
  }, [productSearch, productModalOpen]);

  useEffect(() => {
    if (productModalOpen && searchInputRef.current) {
      searchInputRef.current.focus();
    }
  }, [productModalOpen]);

  const parsedPhysicalStock = physicalStock.trim() === "" ? Number.NaN : Number(physicalStock);
  const adjustmentPreview =
    currentStock !== null
      ? computePhysicalStockAdjustment(currentStock, parsedPhysicalStock)
      : null;

  const handleAdjust = async (event: React.FormEvent) => {
    event.preventDefault();
    setError("");

    if (!adjustmentPreview?.action) {
      return;
    }

    try {
      await apiRequest<Stock>(
        `/api/inventory/stocks/${productId}/${adjustmentPreview.action}`,
        {
          method: "PUT",
          body: JSON.stringify({ quantity: adjustmentPreview.quantity }),
        },
        user.token
      );
      setProductId("");
      setProductName("");
      setCurrentStock(null);
      setPhysicalStock("");
      await loadStocks();
      await loadMovements();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error ajustando stock");
    }
  };

  const selectProduct = async (product: Product) => {
    setProductId(product.id);
    setProductName(product.name);
    setProductModalOpen(false);
    setProductSearch("");

    // Fetch current stock
    try {
      const stockData = await apiRequest<Stock>(
        `/api/inventory/stocks/${product.id}`,
        undefined,
        user.token
      );
      setCurrentStock(stockData.quantity);
    } catch {
      setCurrentStock(0);
    }

    setTimeout(() => productNameInputRef.current?.focus(), 0);
  };

  return (
    <Protected module="inventario">
      <div className="space-y-6">
        <header className="page-header">
          <h2 className="text-xl font-semibold text-slate-900">Inventario</h2>
          <p className="text-sm text-slate-600">
            Consulta existencias y registra el stock físico contado.
          </p>
        </header>

        <form
          onSubmit={handleAdjust}
          className="dev-block-container grid gap-3 rounded-xl bg-white p-4 shadow-sm md:grid-cols-4"
        >
          <DevBlockHeader label="salvia" />

          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">
              Producto
            </label>
            <input
              ref={productNameInputRef}
              data-page-search
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              placeholder="Nombre del producto"
              value={productName}
              onChange={(event) => {
                setProductName(event.target.value);
                if (!event.target.value) {
                  setCurrentStock(null);
                  setProductId("");
                }
              }}
              onKeyDown={(event) => {
                if (event.key === "Enter") {
                  event.preventDefault();
                  const term = event.currentTarget.value.trim();
                  setProductSearch(term);
                  setProductModalOpen(true);
                  if (term) {
                    loadProducts(term).catch(() => { });
                  } else {
                    loadProducts().catch(() => { });
                  }
                }
              }}
              required
            />
          </div>

          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">
              Stock en sistema
            </label>
            <input
              className="rounded-md border border-zinc-200 bg-zinc-50 px-3 py-2 text-sm text-zinc-500 cursor-not-allowed"
              value={currentStock !== null ? currentStock : ""}
              placeholder="-"
              readOnly
              tabIndex={-1}
            />
          </div>

          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">
              Stock físico
            </label>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
              placeholder="0"
              type="number"
              min="0"
              value={physicalStock}
              onChange={(event) => setPhysicalStock(event.target.value)}
              required
            />
          </div>

          <div className="flex flex-col gap-1">
            <label className="text-[10px] font-bold uppercase tracking-wider text-zinc-500 ml-1">
              Ajuste calculado
            </label>
            <div className="flex min-h-[2.5rem] items-center">
              {adjustmentPreview ? (
                <span
                  className={`inventory-adjust-badge ${
                    adjustmentPreview.action === "increase"
                      ? "inventory-adjust-badge-up"
                      : adjustmentPreview.action === "decrease"
                        ? "inventory-adjust-badge-down"
                        : "inventory-adjust-badge-same"
                  }`}
                >
                  {adjustmentPreview.label}
                </span>
              ) : (
                <span className="text-sm text-zinc-500">Ingresa el conteo físico</span>
              )}
            </div>
          </div>

          <div className="md:col-span-4">
            <button className="btn-primary" disabled={!adjustmentPreview?.action}>
              Aplicar ajuste
            </button>
          </div>
          {error && (
            <p className="md:col-span-4 text-sm text-rose-600">{error}</p>
          )}
        </form>

        <div className="dev-block-container overflow-hidden rounded-xl border border-zinc-200 bg-white">
          <DevBlockHeader label="trigo" />
          <table className="w-full text-sm text-zinc-600">
            <thead className="bg-zinc-50 text-left text-xs uppercase text-zinc-500">
              <tr>
                <th className="px-4 py-3">Producto</th>
                <th className="px-4 py-3">Cantidad</th>
                <th className="px-4 py-3">Actualizado</th>
              </tr>
            </thead>
            <tbody>
              {stocks.map((stock) => (
                <tr key={stock.productId} className="border-t border-zinc-100">
                  <td className="px-4 py-3">{stock.productName || stock.productId}</td>
                  <td className="px-4 py-3">{stock.quantity}</td>
                  <td className="px-4 py-3">
                    {formatColombiaDateTime(stock.updatedAt)}
                  </td>
                </tr>
              ))}
              {stocks.length === 0 && (
                <tr>
                  <td
                    colSpan={3}
                    className="px-4 py-6 text-center text-sm text-zinc-500"
                  >
                    No hay stocks registrados.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        <div className="dev-block-container overflow-hidden rounded-xl border border-zinc-200 bg-white p-4">
          <DevBlockHeader label="kardex" />
          <h3 className="text-sm font-semibold text-zinc-800">Movimientos de inventario (Kardex)</h3>
          <p className="mt-1 text-xs text-zinc-600">
            Libro inmutable de entradas, salidas y ajustes. Las fechas se muestran en hora de Colombia.
          </p>
          <div className="mt-3 grid gap-3 md:grid-cols-4">
            <select
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm"
              value={movementProductId}
              onChange={(event) => setMovementProductId(event.target.value)}
            >
              <option value="">Todos los productos</option>
              {stocks.map((stock) => (
                <option key={stock.productId} value={stock.productId}>
                  {stock.productName || stock.productId}
                </option>
              ))}
            </select>
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm"
              type="date"
              value={movementFrom}
              onChange={(event) => setMovementFrom(event.target.value)}
            />
            <input
              className="rounded-md border border-zinc-200 px-3 py-2 text-sm"
              type="date"
              value={movementTo}
              onChange={(event) => setMovementTo(event.target.value)}
            />
            <button
              type="button"
              className="btn-secondary"
              onClick={() => {
                loadMovements().catch((err) =>
                  setError(err instanceof Error ? err.message : "Error cargando movimientos")
                );
              }}
            >
              Filtrar
            </button>
          </div>
          <table className="mt-4 w-full text-sm text-zinc-700">
            <thead className="bg-zinc-50 text-left text-xs uppercase text-zinc-500">
              <tr>
                <th className="px-3 py-2">Fecha</th>
                <th className="px-3 py-2">Producto</th>
                <th className="px-3 py-2">Tipo</th>
                <th className="px-3 py-2">Delta</th>
                <th className="px-3 py-2">Saldo</th>
                <th className="px-3 py-2">Notas</th>
              </tr>
            </thead>
            <tbody>
              {movements.map((movement) => (
                <tr key={movement.id} className="border-t border-zinc-100">
                  <td className="px-3 py-2">{formatColombiaDateTime(movement.createdAtUtc)}</td>
                  <td className="px-3 py-2">
                    {stocks.find((stock) => stock.productId === movement.productId)?.productName || movement.productId}
                  </td>
                  <td className="px-3 py-2">{movement.movementType}</td>
                  <td className="px-3 py-2">{movement.quantityDelta}</td>
                  <td className="px-3 py-2">{movement.balanceAfter}</td>
                  <td className="px-3 py-2">{movement.notes}</td>
                </tr>
              ))}
              {movements.length === 0 && (
                <tr>
                  <td colSpan={6} className="px-3 py-4 text-center text-zinc-500">
                    No hay movimientos registrados.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        {productModalOpen && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
            <div className="dev-block-container w-full max-w-3xl rounded-xl bg-white p-4 shadow-lg">
              <DevBlockHeader label="roble" />
              <div className="flex items-center justify-between">
                <h3 className="text-sm font-semibold text-zinc-800">
                  Buscar producto
                </h3>
                <button
                  onClick={() => {
                    setProductModalOpen(false);
                    setTimeout(() => productNameInputRef.current?.focus(), 0);
                  }}
                  className="btn-secondary text-xs"
                >
                  Cerrar
                </button>
              </div>

              <div className="mt-3">
                <input
                  ref={searchInputRef}
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                  placeholder="Busca por nombre, códigos o descripción"
                  value={productSearch}
                  onChange={(event) => {
                    setProductSearch(event.target.value);
                    setSelectedResultIndex(-1);
                  }}
                  onKeyDown={(event) => {
                    if (event.key === "ArrowDown" || (event.key === "Tab" && !event.shiftKey)) {
                      event.preventDefault();
                      setSelectedResultIndex((prev) =>
                        prev < products.length - 1 ? prev + 1 : 0
                      );
                    } else if (event.key === "ArrowUp" || (event.key === "Tab" && event.shiftKey)) {
                      event.preventDefault();
                      setSelectedResultIndex((prev) =>
                        prev > 0 ? prev - 1 : products.length - 1
                      );
                    } else if (event.key === "Enter" && selectedResultIndex >= 0) {
                      event.preventDefault();
                      const product = products[selectedResultIndex];
                      if (product) {
                        selectProduct(product);
                        setSelectedResultIndex(-1);
                      }
                    }
                  }}
                />
              </div>

              <div className="mt-4 max-h-64 overflow-auto rounded-md border border-zinc-100">
                {products.map((product, index) => (
                  <button
                    key={product.id}
                    onClick={() => {
                      selectProduct(product);
                      setSelectedResultIndex(-1);
                    }}
                    className={`flex w-full flex-col gap-1 border-b border-zinc-100 px-3 py-3 text-left text-sm hover:bg-zinc-50 ${index === selectedResultIndex ? "bg-zinc-100" : ""}`}
                  >
                    <span className="font-medium text-zinc-900">
                      {product.name}
                    </span>
                    <span className="text-xs text-zinc-500">
                      Cod. interno: {product.internalProductCode} · Cod. prov:{" "}
                      {product.supplierProductCode}
                    </span>
                    <span className="text-xs text-zinc-400">
                      {product.description}
                    </span>
                  </button>
                ))}
                {products.length === 0 && (
                  <div className="px-3 py-6 text-center text-xs text-zinc-500">
                    No hay resultados.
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
