"use client";

import { useEffect, useState, useRef } from "react";
import { apiRequest } from "@/lib/api";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import { ResizableInputGroup } from "@/components/ResizableInputGroup";
import { useModalKeyboard } from "@/hooks/useModalKeyboard";

type Product = {
  id: string;
  name: string;
  price: number;
  stock: number;
  salePercentage: number;
  wholesaleSalePercentage: number;
  specialSalePercentage: number;
  iva: number;
  internalProductCode: number;
  consumptionTaxPercentage?: number;
  ibuaPercentage?: number;
  icuiPercentage?: number;
  volumeMl?: number;
  sugarGramsPer100Ml?: number;
};

type TaxConfig = {
  incbRate: number;
  uvtValue: number;
  ibuaLowRatePer100Ml: number;
  ibuaHighRatePer100Ml: number;
};

type Customer = {
  id: string;
  name: string;
  email: string;
  identificationType: "CC" | "NIT";
  identificationNumber: string;
};

type SaleItem = {
  productId: string;
  productName: string;
  quantity: number;
  unitValue: number;
  discount: number;
  total: number;
};

type Sale = {
  id: string;
  createdAt: string;
  grandTotal: number;
  requestedDocumentType: string;
  items: SaleItem[];
};

type ElectronicDocument = {
  id: string;
  numeroDocumento: string;
  tipoDocumento: number;
  estado: number;
  saleId?: string;
  requestedDocumentType?: string;
};

const DEFAULT_INCB_RATE = 73;
const DEFAULT_IBUA_LOW = 42;
const DEFAULT_IBUA_HIGH = 73;

function roundMoney(value: number) {
  return Math.round(value * 100) / 100;
}

function resolveMargin(product: Product, saleType: "detal" | "mayor" | "especial") {
  if (saleType === "especial" && product.specialSalePercentage > 0) {
    return product.specialSalePercentage;
  }
  if (saleType === "mayor" && product.wholesaleSalePercentage > 0) {
    return product.wholesaleSalePercentage;
  }
  return product.salePercentage || 0;
}

function resolveIbuaRate(sugarGramsPer100Ml: number, lowRate: number, highRate: number) {
  if (sugarGramsPer100Ml < 5) return 0;
  if (sugarGramsPer100Ml < 9) return lowRate;
  return highRate;
}

function calculateLine(
  product: Product,
  quantity: number,
  saleType: "detal" | "mayor" | "especial",
  discount: number,
  ibuaLowRate: number,
  ibuaHighRate: number
) {
  const unitPrice = roundMoney(product.price * (1 + resolveMargin(product, saleType) / 100));
  const subtotal = roundMoney(unitPrice * quantity - discount);
  const iva = roundMoney(subtotal * ((product.iva ?? 19) / 100));
  const inc = roundMoney(subtotal * ((product.consumptionTaxPercentage ?? 0) / 100));
  const ibuaRate = resolveIbuaRate(product.sugarGramsPer100Ml ?? 0, ibuaLowRate, ibuaHighRate);
  const ibua = roundMoney(((product.volumeMl ?? 0) * quantity * ibuaRate) / 100);
  const icui = roundMoney(subtotal * ((product.icuiPercentage ?? 0) / 100));
  return {
    unitPrice,
    subtotal,
    total: roundMoney(subtotal + iva + inc + ibua + icui),
  };
}

export default function VentasPage() {
  const { user } = useAuth();
  const [items, setItems] = useState<SaleItem[]>([]);

  // Form State
  const [productName, setProductName] = useState("");
  const [quantity, setQuantity] = useState("");
  const [unitValue, setUnitValue] = useState(0);
  const [total, setTotal] = useState(0);
  const [saleType, setSaleType] = useState<'detal' | 'mayor' | 'especial'>('detal');
  const [paymentMethod, setPaymentMethod] = useState<'efectivo' | 'credito' | 'datafono' | 'tarjeta_credito' | 'transferencia' | 'nequi' | 'daviplata'>('efectivo');
  const [documentType, setDocumentType] = useState<'POS' | 'FEV'>('FEV');
  const [incbRate, setIncbRate] = useState(DEFAULT_INCB_RATE);
  const [ibuaLowRate, setIbuaLowRate] = useState(DEFAULT_IBUA_LOW);
  const [ibuaHighRate, setIbuaHighRate] = useState(DEFAULT_IBUA_HIGH);
  const [plasticBagCount, setPlasticBagCount] = useState("0");
  const [identificationType, setIdentificationType] = useState<'CC' | 'NIT'>('CC');
  const [identificationNumber, setIdentificationNumber] = useState('');
  const [customerName, setCustomerName] = useState('');
  const [customerEmail, setCustomerEmail] = useState('');
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [customerSearch, setCustomerSearch] = useState("");
  const [isCustomerModalOpen, setIsCustomerModalOpen] = useState(false);
  const [electronicDocument, setElectronicDocument] = useState<ElectronicDocument | null>(null);
  const [lastSaleId, setLastSaleId] = useState<string | null>(null);
  const [amountTendered, setAmountTendered] = useState("");
  const [selectedProduct, setSelectedProduct] = useState<Product | null>(null);

  // Search State
  const [products, setProducts] = useState<Product[]>([]);
  const [isProductModalOpen, setIsProductModalOpen] = useState(false);
  const [isPaymentModalOpen, setIsPaymentModalOpen] = useState(false);
  const [productSearch, setProductSearch] = useState("");
  const [selectedProductIndex, setSelectedProductIndex] = useState(-1);

  const [error, setError] = useState("");

  // Refs
  const quantityInputRef = useRef<HTMLInputElement>(null);
  const productInputRef = useRef<HTMLInputElement>(null);
  const searchInputRef = useRef<HTMLInputElement>(null);
  const paymentInputRef = useRef<HTMLInputElement>(null);

  // Keyboard handling for product modal
  useModalKeyboard({
    isOpen: isProductModalOpen,
    onClose: () => {
      setIsProductModalOpen(false);
      setProductSearch("");
      setSelectedProductIndex(-1);
    },
    returnFocusRef: productInputRef,
  });

  // Keyboard handling for payment modal
  useModalKeyboard({
    isOpen: isPaymentModalOpen,
    onClose: () => {
      setIsPaymentModalOpen(false);
    },
    returnFocusRef: productInputRef,
  });



  // Search Modal Effect
  useEffect(() => {
    if (isProductModalOpen) {
      searchInputRef.current?.focus();
      loadProducts(productSearch).catch(() => { });
    }
  }, [isProductModalOpen, productSearch]);

  // Payment Modal Focus Effect
  useEffect(() => {
    if (isPaymentModalOpen) {
      setTimeout(() => paymentInputRef.current?.focus(), 0);
    }
  }, [isPaymentModalOpen]);

  // Price Calculation Logic
  useEffect(() => {
    if (!selectedProduct) {
      setUnitValue(0);
      setTotal(0);
      return;
    }

    const qty = Number(quantity);
    if (!qty || qty <= 0) {
      setUnitValue(0);
      setTotal(0);
      return;
    }

    const calculation = calculateLine(selectedProduct, qty, saleType, 0, ibuaLowRate, ibuaHighRate);
    setUnitValue(calculation.unitPrice);
    setTotal(calculation.total);


  }, [quantity, selectedProduct, saleType, ibuaLowRate, ibuaHighRate]);

  const handleSearchKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === "Enter") {
      e.preventDefault();
      setProductSearch(productName);
      setIsProductModalOpen(true);
    }
  };

  const handleSelectProduct = (product: Product) => {
    setSelectedProduct(product);
    setProductName(product.name);
    setQuantity("1"); // Default to 1
    setIsProductModalOpen(false);
    setSaleType('detal'); // Reset to default
    setTimeout(() => quantityInputRef.current?.focus(), 0);
  };

  const bagCount = Math.max(0, Number(plasticBagCount) || 0);
  const bagTax = roundMoney(bagCount * incbRate);
  const grandTotal = items.reduce((sum, item) => sum + item.total, 0) + bagTax;

  // Rounding Helper (Updated to Ceiling)
  const roundToNearest50 = (value: number) => {
    return Math.ceil(value / 50) * 50;
  };

  const roundedTotal = roundToNearest50(grandTotal);

  useEffect(() => {
    apiRequest<TaxConfig>("/api/sales/tax-config", undefined, user.token)
      .then((config) => {
        if (config.incbRate > 0) setIncbRate(config.incbRate);
        if (config.ibuaLowRatePer100Ml > 0) setIbuaLowRate(config.ibuaLowRatePer100Ml);
        if (config.ibuaHighRatePer100Ml > 0) setIbuaHighRate(config.ibuaHighRatePer100Ml);
      })
      .catch(() => {
        setIncbRate(DEFAULT_INCB_RATE);
      });
  }, [user.token]);

  const loadProducts = async (search?: string) => {
    const query = search ? `?search=${encodeURIComponent(search)}` : "";
    const data = await apiRequest<Product[]>(
      `/api/catalog/products${query}`,
      undefined,
      user.token
    );
    setProducts(data);
  };

  const addItem = () => {
    if (!selectedProduct || !quantity || Number(quantity) <= 0) {
      return;
    }

    setItems((prev) => [
      ...prev,
      {
        productId: selectedProduct.id,
        productName: selectedProduct.name,
        quantity: Number(quantity),
        unitValue: unitValue,
        discount: 0,
        total: total,
      },
    ]);

    // Reset form
    setProductName("");
    setQuantity("");
    setAmountTendered(""); // Reset tendered amount? Optional, maybe keep it. Resetting for now.
    setSelectedProduct(null);
    setUnitValue(0);
    setTotal(0);
    setSaleType('detal');

    // Focus back to product input
    setTimeout(() => productInputRef.current?.focus(), 0);
  };

  const handleQuantityKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === "Enter" || e.key === "Tab") {
      e.preventDefault();
      addItem();
    }
  };

  const handleCreateSale = () => {
    if (items.length === 0) return;
    setError("");

    if (paymentMethod === 'credito') {
      if (!identificationNumber.trim() || identificationNumber.trim() === "222222222222") {
        setError("Debes ingresar la identificación (CC/NIT) para venta a crédito.");
        return;
      }
      void confirmSale(true);
      return;
    }

    setIsPaymentModalOpen(true);
  };

  const confirmSale = async (skipPaymentValidation = false) => {
    if (!skipPaymentValidation && Number(amountTendered) < roundedTotal) {
      // Prevent completing if payment is insufficient
      return;
    }
    setError("");
    try {
      const sale = await apiRequest<Sale>(
        "/api/sales",
        {
          method: "POST",
          body: JSON.stringify({
            items: items.map(i => ({ productId: i.productId, quantity: i.quantity, discount: i.discount })),
            paymentMethod,
            paymentMeans: paymentMethod === "datafono" ? "tarjeta_debito" : paymentMethod,
            paymentForm: paymentMethod === "credito" ? "2" : "1",
            totalAmount: grandTotal,
            requestedDocumentType: documentType,
            saleType,
            plasticBagCount: bagCount,
            clienteId: selectedCustomer?.id ?? null,
            customerIdentificationType: identificationNumber.trim() ? identificationType : "CC",
            customerIdentification: identificationNumber.trim() || "222222222222",
            customerName: customerName.trim() || (identificationNumber.trim() ? identificationNumber.trim() : "CONSUMIDOR FINAL"),
            customerEmail: customerEmail.trim() || "consumidorfinal@example.com"
          }),
        },
        user.token
      );
      setLastSaleId(sale.id);
      setElectronicDocument(null);
      await pollElectronicDocument(sale.id);
      setItems([]);
      setIsPaymentModalOpen(false);
      setAmountTendered("");
      setIdentificationNumber("");
      setCustomerName("");
      setCustomerEmail("");
      setSelectedCustomer(null);
      setPlasticBagCount("0");

      // Optional: Show success message or toast
      // await loadSales(); // Removed per previous step but usually re-fetching is good practice or just rely on local state if avoiding history table
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error creando venta");
      setIsPaymentModalOpen(false);
    }
  };

  const pollElectronicDocument = async (saleId: string) => {
    for (let attempt = 0; attempt < 8; attempt += 1) {
      try {
        const document = await apiRequest<ElectronicDocument>(
          `/api/documentoselectronicos/by-sale/${saleId}`,
          undefined,
          user.token
        );
        setElectronicDocument(document);
        return;
      } catch {
        await new Promise((resolve) => setTimeout(resolve, 750));
      }
    }
  };

  const searchCustomers = async (term: string) => {
    const query = term ? `?search=${encodeURIComponent(term)}` : "";
    const data = await apiRequest<Customer[]>(
      `/api/customers${query}`,
      undefined,
      user.token
    );
    setCustomers(data);
  };

  return (
    <Protected module="ventas">
      <div className="space-y-6 relative">
        <header className="page-header">
          <h2 className="text-xl font-semibold text-slate-900">Ventas</h2>
          <p className="text-sm text-slate-600">
            Caja rápida: el documento por defecto es FEV. Si dejas el cliente en blanco, se emite a consumidor final 222222222222.
          </p>
        </header>

        <div className="dev-block-container rounded-xl bg-white p-4 shadow-sm">
          <DevBlockHeader label="lima" />
          <h3 className="text-sm font-semibold text-zinc-700">
            Crear nueva venta
          </h3>

          <div className="mt-4 flex flex-col gap-4">
            {/* Row 1: Type of Sale & Payment Method (Global) & Total */}
            <div className="flex w-full flex-col items-stretch justify-between gap-4 lg:flex-row lg:items-end">
              <div className="grid w-full gap-4 md:grid-cols-4">
                <div>
                  <label className="mb-1 block text-xs font-medium text-zinc-500">
                    Tipo Venta
                  </label>
                  <select
                    className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                    value={saleType}
                    onChange={(e) => setSaleType(e.target.value as 'detal' | 'mayor' | 'especial')}
                  >
                    <option value="detal">Detal</option>
                    <option value="mayor">Mayor</option>
                    <option value="especial">Especial</option>
                  </select>
                </div>
                <div>
                  <label className="mb-1 block text-xs font-medium text-zinc-500">
                    Documento
                  </label>
                  <select
                    className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                    value={documentType}
                    onChange={(e) => setDocumentType(e.target.value as 'POS' | 'FEV')}
                  >
                  <option value="FEV">Factura Electrónica de Venta (FEV)</option>
                  <option value="POS">Tiquete POS Electrónico</option>
                  </select>
                </div>
                <div>
                  <label className="mb-1 block text-xs font-medium text-zinc-500">
                    Método Pago
                  </label>
                  <select
                    className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                    value={paymentMethod}
                    onChange={(e) => setPaymentMethod(e.target.value as typeof paymentMethod)}
                  >
                    <option value="efectivo">Efectivo</option>
                    <option value="credito">Crédito</option>
                    <option value="datafono">Tarjeta débito / Datáfono</option>
                    <option value="tarjeta_credito">Tarjeta crédito</option>
                    <option value="transferencia">Transferencia</option>
                    <option value="nequi">Nequi</option>
                    <option value="daviplata">Daviplata</option>
                  </select>
                </div>
                <div>
                  <label className="mb-1 block text-xs font-medium text-zinc-500">
                    Bolsas plásticas
                  </label>
                  <input
                    className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                    type="number"
                    min="0"
                    value={plasticBagCount}
                    onChange={(e) => setPlasticBagCount(e.target.value)}
                  />
                </div>
              </div>

              {/* Grand Total Display */}
              <div className="flex flex-col items-end">
                <span className="text-xs font-medium uppercase text-slate-600 tracking-wider">Total Venta</span>
                <span className="tabular-nums text-3xl font-bold text-slate-900">
                  ${grandTotal.toLocaleString('es-CO', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                </span>
              </div>
            </div>

            <div className="grid gap-3 md:grid-cols-4">
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-500">
                  Tipo identificación
                </label>
                <select
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  value={identificationType}
                  onChange={(e) => setIdentificationType(e.target.value as 'CC' | 'NIT')}
                >
                  <option value="CC">CC</option>
                  <option value="NIT">NIT</option>
                </select>
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-500">
                  Identificación
                </label>
                <input
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Opcional: Consumidor Final 222222222222"
                  value={identificationNumber}
                  onChange={(e) => setIdentificationNumber(e.target.value)}
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-500">
                  Cliente
                </label>
                <input
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Nombre o Consumidor Final (si se deja vacío)"
                  value={customerName}
                  onChange={(e) => setCustomerName(e.target.value)}
                />
              </div>
              <div className="flex items-end">
                <button
                  type="button"
                  className="btn-secondary w-full"
                  onClick={() => {
                    setIsCustomerModalOpen(true);
                    void searchCustomers(customerSearch);
                  }}
                >
                  Buscar cliente
                </button>
              </div>
            </div>
            <p className="text-xs text-zinc-600">
              En ventas de contado, FEV y POS, si no escribes identificación se envía CC 222222222222, CONSUMIDOR FINAL y consumidorfinal@example.com.
              El cliente identificado solo es obligatorio en venta a crédito.
            </p>


            {/* Row 2: Item Inputs */}
            {/* Row 2: Item Inputs */}
            <ResizableInputGroup
              columns={[
                {
                  id: "product",
                  label: "Producto",
                  initialWidth: 650,
                  content: (
                    <input
                      ref={productInputRef}
                      data-page-search
                      className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                      placeholder="Buscar (Enter)"
                      value={productName}
                      onChange={(e) => setProductName(e.target.value)}
                      onKeyDown={handleSearchKeyDown}
                    />
                  ),
                },
                {
                  id: "qty",
                  label: "Cantidad",
                  initialWidth: 100,
                  content: (
                    <input
                      ref={quantityInputRef}
                      className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                      placeholder="0"
                      type="number"
                      min="1"
                      value={quantity}
                      onChange={(e) => setQuantity(e.target.value)}
                      onKeyDown={handleQuantityKeyDown}
                    />
                  ),
                },
                {
                  id: "unit",
                  label: "Valor Unitario",
                  initialWidth: 140,
                  content: (
                    <input
                      className="w-full rounded-md border border-zinc-200 bg-zinc-50 px-3 py-2 text-sm text-zinc-500 cursor-not-allowed"
                      value={unitValue ? unitValue.toFixed(2) : ""}
                      readOnly
                      tabIndex={-1}
                    />
                  ),
                },
                {
                  id: "total",
                  label: "Total",
                  initialWidth: 140,
                  content: (
                    <input
                      className="w-full rounded-md border border-zinc-200 bg-zinc-50 px-3 py-2 text-sm text-zinc-500 cursor-not-allowed"
                      value={total ? total.toFixed(2) : ""}
                      readOnly
                      tabIndex={-1}
                    />
                  ),
                },
              ]}
            />
          </div>

          {/* Items List */}
          <div className="mt-4 border rounded-md border-zinc-200 overflow-hidden">
            <table className="w-full text-sm">
              <thead className="bg-zinc-50 text-left text-xs uppercase text-zinc-500">
                <tr>
                  <th className="px-3 py-2">Producto</th>
                  <th className="px-3 py-2">Cant</th>
                  <th className="px-3 py-2">Unitario</th>
                  <th className="px-3 py-2">Subtotal</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-zinc-100">
                {items.map((item, index) => (
                  <tr key={`${item.productId}-${index}`}>
                    <td className="px-3 py-2 font-medium text-zinc-900">{item.productName || item.productId}</td>
                    <td className="px-3 py-2 font-medium text-zinc-900">{item.quantity}</td>
                    <td className="px-3 py-2 font-medium text-zinc-900">{item.unitValue?.toFixed(2)}</td>
                    <td className="px-3 py-2 font-medium text-zinc-900">{item.total?.toFixed(2)}</td>
                  </tr>
                ))}
                {items.length === 0 && (
                  <tr>
                    <td colSpan={4} className="px-3 py-4 text-center text-zinc-500">
                      Agrega items a la venta.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>

          <button
            onClick={handleCreateSale}
            className="btn-primary mt-4"
            disabled={items.length === 0}
          >
            Registrar venta
          </button>
          {error && <p className="mt-2 text-sm text-rose-600">{error}</p>}
          {lastSaleId && (
            <div className="mt-4 rounded-md border border-zinc-200 bg-zinc-50 p-3 text-sm text-zinc-800">
              <p className="font-medium text-zinc-900">Venta registrada: {lastSaleId}</p>
              {electronicDocument ? (
                <p>
                  Documento {electronicDocument.requestedDocumentType || documentType}: {electronicDocument.numeroDocumento} · Estado {electronicDocument.estado}
                  {" "}
                  <a className="text-zinc-900 underline" href={`/documentos/${electronicDocument.id}/tirilla`}>
                    Imprimir tirilla
                  </a>
                </p>
              ) : (
                <p>Generando documento electrónico...</p>
              )}
            </div>
          )}
        </div>



        {/* Product Search Modal */}
        {isProductModalOpen && (
          <div className="fixed inset-0 z-50 flex items-start justify-center bg-black/20 p-4 pt-[10vh] backdrop-blur-sm">
            <div className="w-full max-w-lg rounded-xl bg-white p-4 shadow-xl ring-1 ring-zinc-900/5">
              <div className="mb-3">
                <input
                  ref={searchInputRef}
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Buscar producto..."
                  value={productSearch}
                  onChange={(e) => {
                    setProductSearch(e.target.value);
                    setSelectedProductIndex(-1);
                  }}
                  onKeyDown={(e) => {
                    if (e.key === "ArrowDown" || (e.key === "Tab" && !e.shiftKey)) {
                      e.preventDefault();
                      setSelectedProductIndex((prev) =>
                        prev < products.length - 1 ? prev + 1 : 0
                      );
                    } else if (e.key === "ArrowUp" || (e.key === "Tab" && e.shiftKey)) {
                      e.preventDefault();
                      setSelectedProductIndex((prev) =>
                        prev > 0 ? prev - 1 : products.length - 1
                      );
                    } else if (e.key === "Enter" && selectedProductIndex >= 0) {
                      e.preventDefault();
                      const product = products[selectedProductIndex];
                      if (product) {
                        handleSelectProduct(product);
                        setSelectedProductIndex(-1);
                      }
                    }
                  }}
                />
              </div>
              <div className="max-h-[300px] overflow-y-auto">
                {products.length === 0 ? (
                  <p className="p-2 text-center text-sm text-zinc-500">
                    No se encontraron productos.
                  </p>
                ) : (
                  <ul className="divide-y divide-zinc-100">
                    {products.map((product, index) => (
                      <li
                        key={product.id}
                        className={`cursor-pointer px-3 py-2 hover:bg-zinc-50 ${index === selectedProductIndex ? "bg-zinc-100" : ""}`}
                        onClick={() => {
                          handleSelectProduct(product);
                          setSelectedProductIndex(-1);
                        }}
                      >
                        <div className="font-medium text-zinc-900">
                          {product.name}
                        </div>
                        <div className="text-xs text-zinc-500">
                          Cod: {product.internalProductCode} | Stock: {product.stock}
                        </div>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </div>
          </div>
        )}

        {isCustomerModalOpen && (
          <div className="fixed inset-0 z-50 flex items-start justify-center bg-black/20 p-4 pt-[10vh] backdrop-blur-sm">
            <div className="w-full max-w-lg rounded-xl bg-white p-4 shadow-xl ring-1 ring-zinc-900/5">
              <div className="mb-3 flex gap-2">
                <input
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Buscar cliente..."
                  value={customerSearch}
                  onChange={(e) => {
                    setCustomerSearch(e.target.value);
                    void searchCustomers(e.target.value);
                  }}
                />
                <button className="btn-secondary" onClick={() => setIsCustomerModalOpen(false)}>
                  Cerrar
                </button>
              </div>
              <ul className="max-h-[300px] divide-y divide-zinc-100 overflow-y-auto">
                {customers.map((customer) => (
                  <li
                    key={customer.id}
                    className="cursor-pointer px-3 py-2 hover:bg-zinc-50"
                    onClick={() => {
                      setSelectedCustomer(customer);
                      setCustomerName(customer.name);
                      setCustomerEmail(customer.email);
                      setIdentificationType(customer.identificationType);
                      setIdentificationNumber(customer.identificationNumber);
                      setIsCustomerModalOpen(false);
                    }}
                  >
                    <div className="font-medium text-zinc-900">{customer.name}</div>
                    <div className="text-xs text-zinc-500">
                      {customer.identificationType} {customer.identificationNumber}
                    </div>
                  </li>
                ))}
              </ul>
            </div>
          </div>
        )}

        {/* Payment Confirmation Modal */}
        {isPaymentModalOpen && (
          <div className="fixed inset-0 z-[60] flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
            <div className="w-full max-w-md rounded-xl bg-white p-6 shadow-2xl ring-1 ring-zinc-900/5">
              <h3 className="mb-4 text-lg font-bold text-zinc-900">
                Confirmar Venta
              </h3>

              <div className="space-y-4">
                <div className="flex justify-between border-b border-zinc-100 pb-2">
                  <span className="text-zinc-500">Total a Pagar (Redondeado)</span>
                  <span className="text-xl font-bold text-zinc-900">
                    ${roundedTotal.toLocaleString('es-CO', { minimumFractionDigits: 0, maximumFractionDigits: 0 })}
                  </span>
                </div>

                <div>
                  <label className="mb-1 block text-sm font-medium text-zinc-700">
                    Paga con:
                  </label>
                  <input
                    ref={paymentInputRef}
                    className="w-full rounded-md border border-zinc-300 px-3 py-2 text-lg font-medium text-zinc-900 focus:border-zinc-500 focus:outline-none focus:ring-1 focus:ring-zinc-500"
                    type="number"
                    placeholder="Ingrese valor"
                    value={amountTendered}
                    onChange={(e) => setAmountTendered(e.target.value)}
                    onKeyDown={(e) => {
                      if (e.key === "Enter") {
                        if (Number(amountTendered) >= roundedTotal) {
                          confirmSale();
                        }
                      }
                    }}
                  />
                </div>

                <div className="flex justify-between border-t border-zinc-100 pt-3">
                  <span className="text-zinc-500">Cambio / Devuelta</span>
                  <span className={`text-xl font-bold ${(Number(amountTendered) - roundedTotal) < 0 ? 'text-rose-600' : 'text-emerald-600'}`}>
                    ${(Number(amountTendered) - roundedTotal).toLocaleString('es-CO', { minimumFractionDigits: 0, maximumFractionDigits: 0 })}
                  </span>
                </div>
              </div>

              <div className="mt-6 flex gap-3">
                <button
                  onClick={() => setIsPaymentModalOpen(false)}
                  className="w-full rounded-md border border-zinc-300 bg-white px-4 py-2 text-sm font-medium text-zinc-700 hover:bg-zinc-50 focus:outline-none focus:ring-2 focus:ring-zinc-500/20"
                >
                  Cancelar
                </button>
                <button
                  onClick={() => {
                    void confirmSale();
                  }}
                  disabled={Number(amountTendered) < roundedTotal}
                  className={`w-full rounded-md px-4 py-2 text-sm font-medium text-white focus:outline-none focus:ring-2 focus:ring-zinc-900/20 ${Number(amountTendered) < roundedTotal ? 'bg-zinc-400 cursor-not-allowed' : 'bg-zinc-900 hover:bg-zinc-800'}`}
                >
                  Aceptar
                </button>
              </div>
            </div>
          </div>
        )}
      </div>
    </Protected>
  );
}
