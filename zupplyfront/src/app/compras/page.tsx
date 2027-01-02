"use client";

import { useEffect, useState, useRef } from "react";
import { apiRequest } from "@/lib/api";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import { ResizableInputGroup } from "@/components/ResizableInputGroup";
import { useModalKeyboard } from "@/hooks/useModalKeyboard";
import {
  exactProductCodeMatches,
  resolveExactCodeLookup,
  uniqueProductsById,
} from "@/lib/productCodes";

type Purchase = {
  id: string;
  productId: string;
  internalProductCode: number;
  productName: string;
  supplierId: string;
  quantity: number;
  unitCost?: number;
  supplierName: string;
  supplierInvoiceNumber: string;
  status: string;
  createdAt: string;
  receivedAt?: string | null;
};

type Supplier = {
  id: string;
  name: string;
  contactName: string;
  phone: string;
  email: string;
  address: string;
};

type Product = {
  id: string;
  name: string;
  description: string;
  price: number;
  stock?: number;
  supplierProductCode: number;
  internalProductCode: number;
  barcode?: string;
  salePercentage: number;
  consumptionTaxPercentage: number;
  wholesaleSalePercentage: number;
  specialSalePercentage: number;
  iva: number;
  createdAt: string;
};

type PurchaseItem = {
  productId: string;
  internalProductCode: number;
  productName: string;
  quantity: number;
  cost: number;
  salePercent: number;
  originalSalePercent: number;
};

export default function ComprasPage() {
  const { user } = useAuth();
  const [purchases, setPurchases] = useState<Purchase[]>([]);
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [products, setProducts] = useState<Product[]>([]);
  const [items, setItems] = useState<PurchaseItem[]>([]);
  const [selectedProduct, setSelectedProduct] = useState<Product | null>(null);
  const [form, setForm] = useState({
    productId: "",
    internalProductCode: "",
    productName: "",
    quantity: "",
    cost: "",
    salePercent: "",
    originalSalePercent: "",
    consumptionTax: "",
    wholesaleSale: "",
    specialSale: "",
    stock: "",
    iva: "19",
    productCreatedAt: "",
    supplierId: "",
    supplierName: "",
    supplierInvoiceNumber: "",
  });
  const [productModalOpen, setProductModalOpen] = useState(false);
  const [productSearch, setProductSearch] = useState("");
  const [supplierSearch, setSupplierSearch] = useState("");
  const [supplierModalOpen, setSupplierModalOpen] = useState(false);
  const [error, setError] = useState("");
  const [updating, setUpdating] = useState<string | null>(null);
  const [selectedSupplierIndex, setSelectedSupplierIndex] = useState(-1);
  const [selectedProductIndex, setSelectedProductIndex] = useState(-1);
  const [codeMatches, setCodeMatches] = useState<Product[]>([]);
  const [selectedCodeMatchIndex, setSelectedCodeMatchIndex] = useState(0);
  const [codeMatchModalOpen, setCodeMatchModalOpen] = useState(false);

  // Refs for focus management
  const supplierInputRef = useRef<HTMLInputElement>(null);
  const productNameInputRef = useRef<HTMLInputElement>(null);
  const internalCodeInputRef = useRef<HTMLInputElement>(null);
  const quantityInputRef = useRef<HTMLInputElement>(null);
  const codeMatchModalRef = useRef<HTMLDivElement>(null);

  // Keyboard handling for supplier modal
  useModalKeyboard({
    isOpen: supplierModalOpen,
    onClose: () => {
      setSupplierModalOpen(false);
      setSupplierSearch("");
      setSelectedSupplierIndex(-1);
    },
    returnFocusRef: supplierInputRef,
  });

  // Keyboard handling for product modal
  useModalKeyboard({
    isOpen: productModalOpen,
    onClose: () => {
      setProductModalOpen(false);
      setProductSearch("");
      setSelectedProductIndex(-1);
    },
    returnFocusRef: productNameInputRef,
  });

  useModalKeyboard({
    isOpen: codeMatchModalOpen,
    onClose: () => {
      setCodeMatchModalOpen(false);
      setCodeMatches([]);
      setSelectedCodeMatchIndex(0);
    },
    returnFocusRef: internalCodeInputRef,
  });

  const loadPurchases = async () => {
    const data = await apiRequest<Purchase[]>(
      "/api/purchases",
      undefined,
      user.token
    );
    setPurchases(data);
  };

  useEffect(() => {
    loadPurchases().catch((err) =>
      setError(err instanceof Error ? err.message : "Error cargando compras")
    );
  }, []);

  const loadSuppliers = async (search?: string) => {
    const query = search ? `?search=${encodeURIComponent(search)}` : "";
    const data = await apiRequest<Supplier[]>(
      `/api/suppliers${query}`,
      undefined,
      user.token
    );
    setSuppliers(data);
  };

  const loadProducts = async (search?: string) => {
    const query = search ? `?search=${encodeURIComponent(search)}` : "";
    const data = await apiRequest<Product[]>(
      `/api/catalog/products${query}`,
      undefined,
      user.token
    );
    setProducts(data);
    return data;
  };

  useEffect(() => {
    if (!supplierModalOpen) {
      return;
    }

    loadSuppliers().catch((err) =>
      setError(
        err instanceof Error ? err.message : "Error cargando proveedores"
      )
    );
  }, [supplierModalOpen]);

  useEffect(() => {
    if (!supplierModalOpen) {
      return;
    }

    const handler = setTimeout(() => {
      loadSuppliers(supplierSearch).catch((err) =>
        setError(
          err instanceof Error ? err.message : "Error filtrando proveedores"
        )
      );
    }, 250);

    return () => clearTimeout(handler);
  }, [supplierSearch, supplierModalOpen]);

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

  const handleCreate = async (event: React.FormEvent) => {
    event.preventDefault();
    setError("");

    try {
      if (items.length === 0) {
        setError("Debes agregar al menos un producto.");
        return;
      }

      const invalidItem = items.find((item) => item.internalProductCode <= 0);
      if (invalidItem) {
        setError("Revisa el código interno de los productos agregados.");
        return;
      }

      for (const item of items) {
        await apiRequest<Purchase>(
          "/api/purchases",
          {
            method: "POST",
            body: JSON.stringify({
              productId: item.productId,
              internalProductCode: item.internalProductCode,
              productName: item.productName,
              quantity: item.quantity,
              unitCost: item.cost,
              supplierId: form.supplierId,
              supplierInvoiceNumber: form.supplierInvoiceNumber,
              salePercentage: item.salePercent,
              originalSalePercentage: item.originalSalePercent,
            }),
          },
          user.token
        );
      }
      setForm({
        productId: "",
        internalProductCode: "",
        productName: "",
        quantity: "",
        cost: "",
        salePercent: "",
        originalSalePercent: "",
        consumptionTax: "",
        wholesaleSale: "",
        specialSale: "",
        stock: "",
        iva: "19",
        productCreatedAt: "",
        supplierId: "",
        supplierName: "",
        supplierInvoiceNumber: "",
      });
      setItems([]);
      setSelectedProduct(null);
      await loadPurchases();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error creando compra");
    }
  };

  const handleAddItem = async () => {
    if (!form.productId || !form.internalProductCode || !form.productName) {
      setError("Debes seleccionar un producto válido.");
      return;
    }

    const internalProductCode = Number(form.internalProductCode);
    if (!internalProductCode || internalProductCode <= 0) {
      setError("El código interno es obligatorio.");
      return;
    }

    const quantity = Number(form.quantity);
    const cost = Number(form.cost);

    const salePercent = Number(form.salePercent);
    const originalSalePercent = Number(form.originalSalePercent);

    if (
      !quantity ||
      quantity <= 0 ||
      !cost ||
      cost <= 0
    ) {
      setError("Cantidad y costo deben ser válidos.");
      return;
    }

    setItems((prev) => [
      ...prev,
      {
        productId: form.productId,
        internalProductCode,
        productName: form.productName,
        quantity,
        cost,
        salePercent: salePercent || 0,
        originalSalePercent:
          originalSalePercent && originalSalePercent > 0
            ? originalSalePercent
            : salePercent,
      },
    ]);

    setForm((prev) => ({
      ...prev,
      productId: "",
      internalProductCode: "",
      productName: "",
      quantity: "",
      cost: "",
      salePercent: "",
      originalSalePercent: "",
      consumptionTax: "",
      wholesaleSale: "",
      specialSale: "",
      stock: "",
      iva: "19",
      productCreatedAt: "",
    }));
    setSelectedProduct(null);

    // Focus back to internal code input
    setTimeout(() => internalCodeInputRef.current?.focus(), 0);
  };

  const markReceived = async (id: string) => {
    await apiRequest(
      `/api/purchases/${id}/receive`,
      { method: "PUT" },
      user.token
    );
    await loadPurchases();
  };

  const updateProductInBackend = async (field: string) => {
    if (!selectedProduct) return;

    setUpdating(field);

    try {
      if (field === 'stock') {
        const payload = { quantity: Number(form.stock) };
        await apiRequest<any>(
          `/api/inventory/stocks/${selectedProduct.id}/set`,
          {
            method: "PUT",
            body: JSON.stringify(payload)
          },
          user.token
        );
      } else {
        const payload = {
          name: selectedProduct.name,
          description: selectedProduct.description,
          price: selectedProduct.price,
          supplierProductCode: selectedProduct.supplierProductCode,
          internalProductCode: selectedProduct.internalProductCode,
          salePercentage: Number(form.salePercent),
          consumptionTaxPercentage: Number(form.consumptionTax),
          wholesaleSalePercentage: Number(form.wholesaleSale),
          specialSalePercentage: Number(form.specialSale),
          iva: Number(form.iva),
        };

        await apiRequest(
          `/api/catalog/products/${selectedProduct.id}`,
          {
            method: "PUT",
            body: JSON.stringify(payload),
          },
          user.token
        );
      }

      // Update our local selectedProduct state just in case
      setSelectedProduct({
        ...selectedProduct,
        // stock: payload.stock, // Stock is now managed by inventory
        salePercentage: Number(form.salePercent),
        consumptionTaxPercentage: Number(form.consumptionTax),
        wholesaleSalePercentage: Number(form.wholesaleSale),
        specialSalePercentage: Number(form.specialSale),
        iva: Number(form.iva)
      });

      // Hide the updating indicator after 1 second
      setTimeout(() => {
        setUpdating(null);
      }, 1000);

    } catch (err) {
      setError(err instanceof Error ? err.message : "Error actualizando producto");
      setUpdating(null);
    }
  };

  const handleKeyDownUpdate = (e: React.KeyboardEvent, field: string) => {
    if (e.key === "Enter" || e.key === "Tab") {
      void updateProductInBackend(field);
    }
  };

  const fillProductForm = async (product: Product) => {
    // Fetch current stock from Inventory
    let currentStock = 0;
    try {
      const stockData = await apiRequest<{ productId: string; quantity: number; createdAt: string; updatedAt: string }>(
        `/api/inventory/stocks/${product.id}`,
        undefined,
        user.token
      );
      currentStock = stockData.quantity;
    } catch (e) {
      // If 404 or verify failed, assume 0 or create? 
      // For now assume 0 if not found.
    }

    setSelectedProduct(product);
    setForm((prev) => ({
      ...prev,
      productId: product.id,
      internalProductCode: String(product.internalProductCode),
      productName: product.name,
      cost: String(product.price ?? ""),
      salePercent: String(product.salePercentage ?? ""),
      originalSalePercent: String(product.salePercentage ?? ""),
      consumptionTax: String(product.consumptionTaxPercentage ?? ""),
      wholesaleSale: String(product.wholesaleSalePercentage ?? ""),
      specialSale: String(product.specialSalePercentage ?? ""),
      stock: String(currentStock),
      iva: String(product.iva ?? "19"),
      productCreatedAt: product.createdAt ? new Date(product.createdAt).toISOString().split('T')[0] : "",
    }));
  };

  const currentIva = Number(form.iva) / 100;

  return (
    <Protected module="compras">
      <div className="space-y-6">
        <header className="page-header">
          <h2 className="text-xl font-semibold text-slate-900">Compras</h2>
          <p className="text-sm text-slate-600">
            Registra compras y confirma recepciones.
          </p>
        </header>

        <form
          onSubmit={handleCreate}
          className="dev-block-container flex flex-col gap-3 rounded-xl bg-white p-4 shadow-sm"
        >
          <DevBlockHeader label="mango" />
          <div className="grid w-full gap-3 md:grid-cols-2">
            <div className="flex items-center gap-2">
              <input
                ref={supplierInputRef}
                data-page-search
                className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                placeholder="Proveedor"
                value={form.supplierName}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    supplierName: event.target.value,
                  }))
                }
                onKeyDown={(event) => {
                  if (event.key === "Enter") {
                    event.preventDefault();
                    const term = event.currentTarget.value.trim();
                    setSupplierSearch(term);
                    setSupplierModalOpen(true);
                    if (term) {
                      loadSuppliers(term).catch(() => { });
                    } else {
                      loadSuppliers().catch(() => { });
                    }
                  }
                }}
                required
              />
            </div>
            <div className="flex items-center gap-2">
              <input
                className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                placeholder="Número de factura"
                value={form.supplierInvoiceNumber}
                onChange={(event) =>
                  setForm((prev) => ({
                    ...prev,
                    supplierInvoiceNumber: event.target.value,
                  }))
                }
                required
              />
            </div>
          </div>

          <ResizableInputGroup
            columns={[
              {
                id: "code",
                label: "Código interno",
                initialWidth: 180,
                content: (
                  <input
                    ref={internalCodeInputRef}
                    className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                    placeholder="Código"
                    value={form.internalProductCode ?? ""}
                    onChange={(event) =>
                      setForm((prev) => ({
                        ...prev,
                        internalProductCode: event.target.value,
                      }))
                    }
                    onKeyDown={async (event) => {
                      if (event.key === "Enter") {
                        event.preventDefault();
                        const term = event.currentTarget.value.trim();
                        if (!term) {
                          setProductSearch("");
                          setProductModalOpen(true);
                          loadProducts().catch(() => { });
                          return;
                        }

                        try {
                          const matches = await apiRequest<Product[]>(
                            `/api/catalog/products/by-code?code=${encodeURIComponent(term)}`,
                            undefined,
                            user.token
                          );
                          const exactMatches = uniqueProductsById(
                            exactProductCodeMatches(matches, term)
                          );
                          const action = resolveExactCodeLookup(exactMatches);
                          if (action === "select") {
                            await fillProductForm(exactMatches[0]);
                            return;
                          }
                          if (action === "choose") {
                            setProductModalOpen(false);
                            setCodeMatches(exactMatches);
                            setSelectedCodeMatchIndex(0);
                            setCodeMatchModalOpen(true);
                            return;
                          }
                        } catch {
                          // Si la búsqueda exacta falla, se usa el listado.
                        }

                        const result = await loadProducts(term);
                        const exactFromSearch = uniqueProductsById(
                          exactProductCodeMatches(result, term)
                        );
                        const fallbackAction = resolveExactCodeLookup(exactFromSearch);
                        if (fallbackAction === "select") {
                          await fillProductForm(exactFromSearch[0]);
                          return;
                        }
                        if (fallbackAction === "choose") {
                          setProductModalOpen(false);
                          setCodeMatches(exactFromSearch);
                          setSelectedCodeMatchIndex(0);
                          setCodeMatchModalOpen(true);
                          return;
                        }

                        setProductSearch(term);
                        setProductModalOpen(true);
                        loadProducts(term).catch(() => { });
                      }
                    }}
                  />
                ),
              },
              {
                id: "name",
                label: "Nombre producto",
                initialWidth: 220,
                content: (
                  <input
                    ref={productNameInputRef}
                    className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                    placeholder="Nombre"
                    value={form.productName ?? ""}
                    onChange={(event) =>
                      setForm((prev) => ({
                        ...prev,
                        productName: event.target.value,
                      }))
                    }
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
                  />
                ),
              },
              {
                id: "qty",
                label: "Cantidad",
                initialWidth: 120,
                content: (
                  <input
                    ref={quantityInputRef}
                    className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                    placeholder="0"
                    type="number"
                    value={form.quantity ?? ""}
                    onChange={(event) =>
                      setForm((prev) => ({
                        ...prev,
                        quantity: event.target.value,
                      }))
                    }
                  />
                ),
              },
              {
                id: "cost",
                label: "Costo",
                initialWidth: 140,
                content: (
                  <input
                    className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                    placeholder="0.00"
                    type="number"
                    value={form.cost ?? ""}
                    onChange={(event) =>
                      setForm((prev) => ({ ...prev, cost: event.target.value }))
                    }
                    onKeyDown={(event) => {
                      if (event.key === "Enter" || event.key === "Tab") {
                        event.preventDefault();

                        // Check if quantity is valid
                        const quantity = Number(form.quantity);
                        if (!quantity || quantity <= 0) {
                          // Focus quantity input if it's empty or zero
                          setTimeout(() => quantityInputRef.current?.focus(), 0);
                          return;
                        }

                        // Add item if quantity is valid
                        void handleAddItem();
                      }
                    }}
                  />
                ),
              },
              {
                id: "val",
                label: "Valor + IVA",
                initialWidth: 140,
                content: (
                  <input
                    className="w-full rounded-md border border-zinc-200 bg-zinc-50 px-3 py-2 text-sm text-zinc-500 cursor-not-allowed"
                    value={
                      form.cost
                        ? (Number(form.cost) * (1 + currentIva)).toFixed(2)
                        : ""
                    }
                    readOnly
                    tabIndex={-1}
                  />
                ),
              },
              {
                id: "total",
                label: "Total",
                initialWidth: 160,
                content: (
                  <input
                    className="w-full rounded-md border border-zinc-200 bg-zinc-50 px-3 py-2 text-sm text-zinc-500 cursor-not-allowed"
                    value={
                      form.cost && form.quantity
                        ? (
                          Number(form.cost) *
                          (1 + currentIva) *
                          Number(form.quantity)
                        ).toFixed(2)
                        : ""
                    }
                    readOnly
                    tabIndex={-1}
                  />
                ),
              },
            ]}
          />

          <div className="grid grid-cols-1 md:grid-cols-4 gap-3">
            <div className="flex flex-col gap-1">
              <label className="text-xs font-semibold text-zinc-500 uppercase flex items-center gap-2">
                Stock
                {updating === 'stock' && (
                  <span className="text-[10px] font-medium text-emerald-600 animate-pulse">
                    actualizando
                  </span>
                )}
              </label>
              <input
                className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                type="number"
                min={0}
                value={form.stock}
                onChange={(e) => setForm(prev => ({ ...prev, stock: e.target.value }))}
                onBlur={() => void updateProductInBackend('stock')}
                onKeyDown={(e) => handleKeyDownUpdate(e, 'stock')}
              />
            </div>
            <div className="flex flex-col gap-1">
              <label className="text-xs font-semibold text-zinc-500 uppercase flex items-center gap-2">
                % Venta
                {updating === 'salePercent' && (
                  <span className="text-[10px] font-medium text-emerald-600 animate-pulse">
                    actualizando
                  </span>
                )}
              </label>
              <input
                className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                type="number"
                min={0}
                max={100}
                value={form.salePercent}
                onChange={(e) => setForm(prev => ({ ...prev, salePercent: e.target.value }))}
                onBlur={() => void updateProductInBackend('salePercent')}
                onKeyDown={(e) => handleKeyDownUpdate(e, 'salePercent')}
              />
            </div>
            <div className="flex flex-col gap-1">
              <label className="text-xs font-semibold text-zinc-500 uppercase flex items-center gap-2">
                % Venta Mayor
                {updating === 'wholesaleSale' && (
                  <span className="text-[10px] font-medium text-emerald-600 animate-pulse">
                    actualizando
                  </span>
                )}
              </label>
              <input
                className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                type="number"
                min={0}
                max={100}
                value={form.wholesaleSale}
                onChange={(e) => setForm(prev => ({ ...prev, wholesaleSale: e.target.value }))}
                onBlur={() => void updateProductInBackend('wholesaleSale')}
                onKeyDown={(e) => handleKeyDownUpdate(e, 'wholesaleSale')}
              />
            </div>
            <div className="flex flex-col gap-1">
              <label className="text-xs font-semibold text-zinc-500 uppercase flex items-center gap-2">
                % Venta Especial
                {updating === 'specialSale' && (
                  <span className="text-[10px] font-medium text-emerald-600 animate-pulse">
                    actualizando
                  </span>
                )}
              </label>
              <input
                className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                type="number"
                min={0}
                max={100}
                value={form.specialSale}
                onChange={(e) => setForm(prev => ({ ...prev, specialSale: e.target.value }))}
                onBlur={() => void updateProductInBackend('specialSale')}
                onKeyDown={(e) => handleKeyDownUpdate(e, 'specialSale')}
              />
            </div>
          </div>

          <div className="md:col-span-3">
            <button className="btn-primary" disabled={items.length === 0}>
              Registrar compra
            </button>
            <button
              type="button"
              onClick={() => void handleAddItem()}
              className="btn-secondary ml-3"
            >
              Agregar producto
            </button>
          </div>
          {error && (
            <p className="md:col-span-3 text-sm text-rose-600">{error}</p>
          )}
        </form>

        <div className="dev-block-container rounded-xl border border-zinc-200 bg-white p-4">
          <DevBlockHeader label="kiwi" />
          <h3 className="text-sm font-semibold text-zinc-700">
            Productos en la compra
          </h3>
          <div className="mt-3 max-h-[520px] overflow-y-auto">
            <table className="w-full min-w-[900px] text-sm">
              <thead className="sticky top-0 bg-zinc-50 text-left text-xs uppercase text-zinc-500">
                <tr>
                  <th className="px-3 py-2">Producto</th>
                  <th className="px-3 py-2">Cod. Interno</th>
                  <th className="px-3 py-2">Cantidad</th>
                  <th className="px-3 py-2">Costo</th>
                  <th className="px-3 py-2">Valor</th>
                  <th className="px-3 py-2">Total</th>
                  <th className="px-3 py-2">% Venta</th>
                </tr>
              </thead>
              <tbody>
                {items.map((item, index) => {
                  const valor = item.cost * (1 + currentIva);
                  const total = valor * item.quantity;
                  const hasInvalidCode = item.internalProductCode <= 0;
                  return (
                    <tr
                      key={`${item.productId}-${index}`}
                      className={`border-t text-zinc-800 ${hasInvalidCode ? "bg-rose-50 text-rose-700" : ""
                        }`}
                    >
                      <td className="px-3 py-2">{item.productName}</td>
                      <td className="px-3 py-2">
                        {item.internalProductCode}
                        {hasInvalidCode && (
                          <span className="ml-2 text-xs text-rose-600">
                            Código inválido
                          </span>
                        )}
                      </td>
                      <td className="px-3 py-2">{item.quantity}</td>
                      <td className="px-3 py-2">{item.cost.toFixed(2)}</td>
                      <td className="px-3 py-2">{valor.toFixed(2)}</td>
                      <td className="px-3 py-2">{total.toFixed(2)}</td>
                      <td className="px-3 py-2">{item.salePercent}%</td>
                    </tr>
                  );
                })}
                {items.length === 0 && (
                  <tr>
                    <td
                      colSpan={7}
                      className="px-3 py-6 text-center text-xs text-zinc-500"
                    >
                      Aún no has agregado productos.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </div>

        <div className="dev-block-container overflow-hidden rounded-xl border border-zinc-200 bg-white">
          <DevBlockHeader label="cacao" />
          <table className="w-full min-w-[900px] text-sm">
            <thead className="bg-zinc-50 text-left text-xs uppercase text-zinc-500">
              <tr>
                <th className="px-4 py-3">Producto</th>
                <th className="px-4 py-3">Cod. Interno</th>
                <th className="px-4 py-3">Cantidad</th>
                <th className="px-4 py-3">Proveedor</th>
                <th className="px-4 py-3">Factura</th>
                <th className="px-4 py-3">Estado</th>
                <th className="px-4 py-3"></th>
              </tr>
            </thead>
            <tbody>
              {purchases.map((purchase) => (
                <tr key={purchase.id} className="border-t border-zinc-100">
                  <td className="px-4 py-3 text-zinc-600">{purchase.productName}</td>
                  <td className="px-4 py-3 text-zinc-600">{purchase.internalProductCode}</td>
                  <td className="px-4 py-3 text-zinc-600">{purchase.quantity}</td>
                  <td className="px-4 py-3 text-zinc-600">{purchase.supplierName}</td>
                  <td className="px-4 py-3 text-zinc-600">{purchase.supplierInvoiceNumber}</td>
                  <td className="px-4 py-3 text-zinc-600">{purchase.status}</td>
                  <td className="px-4 py-3 text-right">
                    {purchase.status !== "Received" && (
                      <button
                        onClick={() => markReceived(purchase.id)}
                        className="text-xs text-blue-600"
                      >
                        Marcar recibido
                      </button>
                    )}
                  </td>
                </tr>
              ))}
              {purchases.length === 0 && (
                <tr>
                  <td
                    colSpan={5}
                    className="px-4 py-6 text-center text-sm text-zinc-500"
                  >
                    No hay compras registradas.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>

        {supplierModalOpen && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
            <div className="dev-block-container w-full max-w-2xl rounded-xl bg-white p-4 shadow-lg">
              <DevBlockHeader label="olivo" />
              <div className="flex items-center justify-between">
                <h3 className="text-sm font-semibold text-zinc-800">
                  Seleccionar proveedor
                </h3>
                <button
                  onClick={() => setSupplierModalOpen(false)}
                  className="btn-secondary text-xs"
                >
                  Cerrar
                </button>
              </div>

              <div className="mt-3">
                <input
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                  placeholder="Buscar por nombre, contacto, email o teléfono"
                  value={supplierSearch}
                  autoFocus
                  onChange={(event) => {
                    setSupplierSearch(event.target.value);
                    setSelectedSupplierIndex(-1);
                  }}
                  onKeyDown={(event) => {
                    if (event.key === "ArrowDown" || (event.key === "Tab" && !event.shiftKey)) {
                      event.preventDefault();
                      setSelectedSupplierIndex((prev) =>
                        prev < suppliers.length - 1 ? prev + 1 : 0
                      );
                    } else if (event.key === "ArrowUp" || (event.key === "Tab" && event.shiftKey)) {
                      event.preventDefault();
                      setSelectedSupplierIndex((prev) =>
                        prev > 0 ? prev - 1 : suppliers.length - 1
                      );
                    } else if (event.key === "Enter" && selectedSupplierIndex >= 0) {
                      event.preventDefault();
                      const supplier = suppliers[selectedSupplierIndex];
                      if (supplier) {
                        setForm((prev) => ({
                          ...prev,
                          supplierId: supplier.id,
                          supplierName: supplier.name,
                        }));
                        setSupplierModalOpen(false);
                        setSelectedSupplierIndex(-1);
                        setTimeout(() => supplierInputRef.current?.focus(), 0);
                      }
                    }
                  }}
                />
              </div>

              <div className="mt-4 max-h-64 overflow-auto rounded-md border border-zinc-100">
                {suppliers.map((supplier, index) => (
                  <button
                    key={supplier.id}
                    onClick={() => {
                      setForm((prev) => ({
                        ...prev,
                        supplierId: supplier.id,
                        supplierName: supplier.name,
                      }));
                      setSupplierModalOpen(false);
                      setSelectedSupplierIndex(-1);
                      setTimeout(() => supplierInputRef.current?.focus(), 0);
                    }}
                    className={`flex w-full flex-col gap-1 border-b border-zinc-100 px-3 py-3 text-left text-sm hover:bg-zinc-50 ${index === selectedSupplierIndex ? "bg-zinc-100" : ""}`}
                  >
                    <span className="font-medium text-zinc-900">
                      {supplier.name}
                    </span>
                    <span className="text-xs text-zinc-500">
                      {supplier.contactName} · {supplier.email} ·{" "}
                      {supplier.phone}
                    </span>
                    <span className="text-xs text-zinc-400">
                      {supplier.address}
                    </span>
                  </button>
                ))}
                {suppliers.length === 0 && (
                  <div className="px-3 py-6 text-center text-xs text-zinc-500">
                    No hay proveedores disponibles.
                  </div>
                )}
              </div>
            </div>
          </div>
        )}

        {productModalOpen && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
            <div className="dev-block-container w-full max-w-3xl rounded-xl bg-white p-4 shadow-lg">
              <DevBlockHeader label="cedro" />
              <div className="flex items-center justify-between">
                <h3 className="text-sm font-semibold text-zinc-800">
                  Buscar producto
                </h3>
                <button
                  onClick={() => setProductModalOpen(false)}
                  className="btn-secondary text-xs"
                >
                  Cerrar
                </button>
              </div>

              <div className="mt-3">
                <input
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                  placeholder="Busca por nombre, códigos o descripción"
                  value={productSearch}
                  autoFocus
                  onChange={(event) => {
                    setProductSearch(event.target.value);
                    setSelectedProductIndex(-1);
                  }}
                  onKeyDown={(event) => {
                    if (event.key === "ArrowDown" || (event.key === "Tab" && !event.shiftKey)) {
                      event.preventDefault();
                      setSelectedProductIndex((prev) =>
                        prev < products.length - 1 ? prev + 1 : 0
                      );
                    } else if (event.key === "ArrowUp" || (event.key === "Tab" && event.shiftKey)) {
                      event.preventDefault();
                      setSelectedProductIndex((prev) =>
                        prev > 0 ? prev - 1 : products.length - 1
                      );
                    } else if (event.key === "Enter" && selectedProductIndex >= 0) {
                      event.preventDefault();
                      const product = products[selectedProductIndex];
                      if (product) {
                        fillProductForm(product).catch(() => { });
                        setProductModalOpen(false);
                        setSelectedProductIndex(-1);
                        setTimeout(() => productNameInputRef.current?.focus(), 0);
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
                      fillProductForm(product).catch(() => { });
                      setProductModalOpen(false);
                      setSelectedProductIndex(-1);
                      setTimeout(() => productNameInputRef.current?.focus(), 0);
                    }}
                    className={`flex w-full flex-col gap-1 border-b border-zinc-100 px-3 py-3 text-left text-sm hover:bg-zinc-50 ${index === selectedProductIndex ? "bg-zinc-100" : ""}`}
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

        {codeMatchModalOpen && (
          <div className="fixed inset-0 z-50 flex items-start justify-center bg-black/20 p-4 pt-[10vh] backdrop-blur-sm">
            <div
              ref={codeMatchModalRef}
              className="w-full max-w-2xl rounded-xl bg-white p-4 shadow-xl ring-1 ring-zinc-900/5"
              role="dialog"
              aria-modal="true"
              aria-labelledby="compras-code-match-title"
              tabIndex={-1}
              onKeyDown={(event) => {
                if (event.key === "ArrowDown" || (event.key === "Tab" && !event.shiftKey)) {
                  event.preventDefault();
                  setSelectedCodeMatchIndex((prev) =>
                    prev < codeMatches.length - 1 ? prev + 1 : 0
                  );
                } else if (event.key === "ArrowUp" || (event.key === "Tab" && event.shiftKey)) {
                  event.preventDefault();
                  setSelectedCodeMatchIndex((prev) =>
                    prev > 0 ? prev - 1 : codeMatches.length - 1
                  );
                } else if (event.key === "Enter") {
                  event.preventDefault();
                  const product = codeMatches[selectedCodeMatchIndex];
                  if (product) {
                    fillProductForm(product).catch(() => { });
                    setCodeMatchModalOpen(false);
                    setCodeMatches([]);
                    setTimeout(() => quantityInputRef.current?.focus(), 0);
                  }
                }
              }}
            >
              <h3 id="compras-code-match-title" className="text-sm font-semibold text-zinc-900">
                Varios productos con el mismo código
              </h3>
              <p className="mt-1 text-sm text-zinc-600">
                Usa flechas para moverte, Enter para elegir y Esc para cerrar.
              </p>
              <ul className="mt-3 max-h-[360px] divide-y divide-zinc-100 overflow-y-auto">
                {codeMatches.map((product, index) => (
                  <li
                    key={product.id}
                    className={`cursor-pointer px-3 py-2 ${index === selectedCodeMatchIndex ? "bg-zinc-100" : "hover:bg-zinc-50"}`}
                    onClick={() => {
                      fillProductForm(product).catch(() => { });
                      setCodeMatchModalOpen(false);
                      setCodeMatches([]);
                      setTimeout(() => quantityInputRef.current?.focus(), 0);
                    }}
                  >
                    <div className="font-medium text-zinc-900">{product.name}</div>
                    <div className="text-xs text-zinc-600">
                      Código interno: {product.internalProductCode} · Código de barras: {product.barcode || "—"}
                    </div>
                    <div className="text-xs text-zinc-600">
                      Costo base: ${Number(product.price ?? 0).toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                    </div>
                  </li>
                ))}
              </ul>
            </div>
          </div>
        )}
      </div>
    </Protected>
  );
}
