"use client";

import { useEffect, useMemo, useState, useRef } from "react";
import { apiRequest } from "@/lib/api";
import { useAuth } from "@/components/AuthProvider";
import { Protected } from "@/components/Protected";
import { DevBlockHeader } from "@/components/DevBlockHeader";
import { ResizableInputGroup } from "@/components/ResizableInputGroup";
import { useModalKeyboard } from "@/hooks/useModalKeyboard";
import { normalizeIdentification } from "@/lib/identification";
import {
  isPlasticBagProduct,
  packagingBagBreakdown,
  LARGE_BAG_BARCODE,
  SMALL_BAG_BARCODE,
} from "@/lib/plasticBags";
import {
  isSupervisedSale,
  saleTypeFromCustomerTier,
  supervisorBanner,
  type SaleType,
} from "@/lib/saleTier";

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
  barcode?: string;
  consumptionTaxPercentage?: number;
  ibuaPercentage?: number;
  icuiPercentage?: number;
  volumeMl?: number;
  sugarGramsPer100Ml?: number;
  isIncbExempt?: boolean;
};

type TaxConfig = {
  incbRate: number;
  uvtValue: number;
  ibuaLowRatePer100Ml: number;
  ibuaHighRatePer100Ml: number;
  issuerIsIvaResponsible?: boolean;
};

type Customer = {
  id: string;
  name: string;
  email: string;
  identificationType: "CC" | "NIT";
  identificationNumber: string;
  priceTier?: "Detal" | "Mayor" | "Especial";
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
const REQUESTED_DOCUMENT_TYPE = "FEV";

function roundMoney(value: number) {
  return Math.round(value * 100) / 100;
}

function resolveMargin(product: Product, saleType: SaleType) {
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
  saleType: SaleType,
  discount: number,
  ibuaLowRate: number,
  ibuaHighRate: number
) {
  const margin = isPlasticBagProduct(product) ? 0 : resolveMargin(product, saleType);
  const unitPrice = roundMoney(product.price * (1 + margin / 100));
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

  const [productName, setProductName] = useState("");
  const [quantity, setQuantity] = useState("");
  const [unitValue, setUnitValue] = useState(0);
  const [total, setTotal] = useState(0);
  const [saleType, setSaleType] = useState<SaleType>("detal");
  const [paymentMethod, setPaymentMethod] = useState<'efectivo' | 'credito' | 'datafono' | 'tarjeta_credito' | 'transferencia' | 'nequi' | 'daviplata'>('efectivo');
  const [incbRate, setIncbRate] = useState(DEFAULT_INCB_RATE);
  const [ibuaLowRate, setIbuaLowRate] = useState(DEFAULT_IBUA_LOW);
  const [ibuaHighRate, setIbuaHighRate] = useState(DEFAULT_IBUA_HIGH);
  const [smallBagQty, setSmallBagQty] = useState("0");
  const [largeBagQty, setLargeBagQty] = useState("0");
  const [bagsAreForPacking, setBagsAreForPacking] = useState(true);
  const [issuerIsIvaResponsible, setIssuerIsIvaResponsible] = useState(true);
  const [smallBag, setSmallBag] = useState<Product | null>(null);
  const [largeBag, setLargeBag] = useState<Product | null>(null);
  const [identificationType, setIdentificationType] = useState<'CC' | 'NIT'>('CC');
  const [identificationNumber, setIdentificationNumber] = useState('');
  const [customerName, setCustomerName] = useState('');
  const [customerEmail, setCustomerEmail] = useState('');
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [customerSearch, setCustomerSearch] = useState("");
  const [selectedCustomerIndex, setSelectedCustomerIndex] = useState(-1);
  const [isCustomerModalOpen, setIsCustomerModalOpen] = useState(false);
  const [customerLookupNotice, setCustomerLookupNotice] = useState("");
  const [electronicDocument, setElectronicDocument] = useState<ElectronicDocument | null>(null);
  const [lastSaleId, setLastSaleId] = useState<string | null>(null);
  const [amountTendered, setAmountTendered] = useState("");
  const [selectedProduct, setSelectedProduct] = useState<Product | null>(null);

  const [products, setProducts] = useState<Product[]>([]);
  const [isProductModalOpen, setIsProductModalOpen] = useState(false);
  const [isCheckoutModalOpen, setIsCheckoutModalOpen] = useState(false);
  const [isPaymentModalOpen, setIsPaymentModalOpen] = useState(false);
  const [productSearch, setProductSearch] = useState("");
  const [selectedProductIndex, setSelectedProductIndex] = useState(-1);

  const [error, setError] = useState("");

  const quantityInputRef = useRef<HTMLInputElement>(null);
  const productInputRef = useRef<HTMLInputElement>(null);
  const searchInputRef = useRef<HTMLInputElement>(null);
  const paymentInputRef = useRef<HTMLInputElement>(null);
  const identificationInputRef = useRef<HTMLInputElement>(null);
  const customerInputRef = useRef<HTMLInputElement>(null);
  const customerSearchInputRef = useRef<HTMLInputElement>(null);
  const checkoutConfirmRef = useRef<HTMLButtonElement>(null);

  useModalKeyboard({
    isOpen: isProductModalOpen,
    onClose: () => {
      setIsProductModalOpen(false);
      setProductSearch("");
      setSelectedProductIndex(-1);
    },
    returnFocusRef: productInputRef,
  });

  useModalKeyboard({
    isOpen: isCustomerModalOpen,
    onClose: () => {
      setIsCustomerModalOpen(false);
      setSelectedCustomerIndex(-1);
    },
    returnFocusRef: customerInputRef,
  });

  useModalKeyboard({
    isOpen: isCheckoutModalOpen,
    onClose: () => setIsCheckoutModalOpen(false),
    returnFocusRef: productInputRef,
  });

  useModalKeyboard({
    isOpen: isPaymentModalOpen,
    onClose: () => {
      setIsPaymentModalOpen(false);
    },
    returnFocusRef: productInputRef,
  });

  useEffect(() => {
    if (isProductModalOpen) {
      searchInputRef.current?.focus();
      loadProducts(productSearch).catch(() => { });
    }
  }, [isProductModalOpen, productSearch]);

  useEffect(() => {
    if (isCustomerModalOpen) {
      setTimeout(() => customerSearchInputRef.current?.focus(), 0);
      void searchCustomers(customerSearch);
    }
  }, [isCustomerModalOpen, customerSearch]);

  useEffect(() => {
    if (isCheckoutModalOpen) {
      setTimeout(() => checkoutConfirmRef.current?.focus(), 0);
    }
  }, [isCheckoutModalOpen]);

  useEffect(() => {
    if (isPaymentModalOpen) {
      setTimeout(() => paymentInputRef.current?.focus(), 0);
    }
  }, [isPaymentModalOpen]);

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

  const applyCustomer = (customer: Customer) => {
    setSelectedCustomer(customer);
    setCustomerName(customer.name);
    setCustomerEmail(customer.email);
    setIdentificationType(customer.identificationType);
    setIdentificationNumber(normalizeIdentification(customer.identificationNumber));
    setSaleType(saleTypeFromCustomerTier(customer.priceTier));
    setCustomerLookupNotice(`Cliente ${customer.name} · tarifa ${saleTypeFromCustomerTier(customer.priceTier).toUpperCase()}`);
    setIsCustomerModalOpen(false);
    setSelectedCustomerIndex(-1);
  };

  const handleSelectProduct = (product: Product) => {
    setSelectedProduct(product);
    setProductName(product.name);
    setQuantity("1");
    setIsProductModalOpen(false);
    setTimeout(() => quantityInputRef.current?.focus(), 0);
  };

  const smallQty = Math.max(0, Number(smallBagQty) || 0);
  const largeQty = Math.max(0, Number(largeBagQty) || 0);
  const bagCount = smallQty + largeQty;
  const saleHasNonBagProduct = items.some((item) => !isPlasticBagProduct({ name: item.productName }));
  const smallBagBreakdown = smallBag
    ? packagingBagBreakdown({
        unitPrice: smallBag.price,
        quantity: smallQty,
        ivaRate: smallBag.iva ?? 19,
        incbRate,
        isPackagingBag: bagsAreForPacking,
        isIncbExempt: Boolean(smallBag.isIncbExempt),
        issuerIsIvaResponsible,
        saleHasNonBagProduct,
      })
    : { subtotal: 0, iva: 0, incb: 0, total: 0 };
  const largeBagBreakdown = largeBag
    ? packagingBagBreakdown({
        unitPrice: largeBag.price,
        quantity: largeQty,
        ivaRate: largeBag.iva ?? 19,
        incbRate,
        isPackagingBag: bagsAreForPacking,
        isIncbExempt: Boolean(largeBag.isIncbExempt),
        issuerIsIvaResponsible,
        saleHasNonBagProduct,
      })
    : { subtotal: 0, iva: 0, incb: 0, total: 0 };
  const bagsTotal = smallBagBreakdown.total + largeBagBreakdown.total;
  const itemsTotal = items.reduce((sum, item) => sum + item.total, 0);
  const itemsSubtotal = items.reduce((sum, item) => sum + item.unitValue * item.quantity, 0);
  const grandTotal = itemsTotal + bagsTotal;
  const taxesTotal = roundMoney(grandTotal - itemsSubtotal - (smallBag ? smallBag.price * smallQty : 0) - (largeBag ? largeBag.price * largeQty : 0));

  const roundToNearest50 = (value: number) => Math.ceil(value / 50) * 50;
  const roundedTotal = roundToNearest50(grandTotal);
  const banner = supervisorBanner(saleType);
  const moduleClass = saleType === "mayor"
    ? "sales-module sales-module-mayor"
    : saleType === "especial"
      ? "sales-module sales-module-especial"
      : "sales-module";

  useEffect(() => {
    apiRequest<TaxConfig>("/api/sales/tax-config", undefined, user.token)
      .then((config) => {
        if (config.incbRate > 0) setIncbRate(config.incbRate);
        if (config.ibuaLowRatePer100Ml > 0) setIbuaLowRate(config.ibuaLowRatePer100Ml);
        if (config.ibuaHighRatePer100Ml > 0) setIbuaHighRate(config.ibuaHighRatePer100Ml);
        if (typeof config.issuerIsIvaResponsible === "boolean") {
          setIssuerIsIvaResponsible(config.issuerIsIvaResponsible);
        }
      })
      .catch(() => {
        setIncbRate(DEFAULT_INCB_RATE);
      });
  }, [user.token]);

  useEffect(() => {
    apiRequest<Product[]>("/api/catalog/products?search=BOLSA", undefined, user.token)
      .then((data) => {
        setSmallBag(data.find((product) => (product.barcode ?? "").toUpperCase() === SMALL_BAG_BARCODE) ?? data.find((product) => product.internalProductCode === 90001) ?? null);
        setLargeBag(data.find((product) => (product.barcode ?? "").toUpperCase() === LARGE_BAG_BARCODE) ?? data.find((product) => product.internalProductCode === 90002) ?? null);
      })
      .catch(() => {
        setSmallBag(null);
        setLargeBag(null);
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

    setProductName("");
    setQuantity("");
    setAmountTendered("");
    setSelectedProduct(null);
    setUnitValue(0);
    setTotal(0);
    setTimeout(() => productInputRef.current?.focus(), 0);
  };

  const handleQuantityKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === "Enter" || e.key === "Tab") {
      e.preventDefault();
      addItem();
    }
  };

  const lookupCustomerByIdentification = async () => {
    const normalized = normalizeIdentification(identificationNumber);
    setCustomerLookupNotice("");
    setError("");
    if (!normalized) {
      setSelectedCustomer(null);
      setSaleType("detal");
      setCustomerLookupNotice("Sin identificación: la venta queda a consumidor final 222222222222 y tarifa Detal.");
      return;
    }

    try {
      const customer = await apiRequest<Customer>(
        `/api/customers/by-identification?number=${encodeURIComponent(normalized)}`,
        undefined,
        user.token
      );
      applyCustomer(customer);
    } catch {
      setSelectedCustomer(null);
      setSaleType("detal");
      setCustomerLookupNotice(`No se encontró un cliente con identificación exacta ${normalized}. El carrito se conserva.`);
    }
  };

  const openCustomerSearch = () => {
    setCustomerSearch(customerName);
    setSelectedCustomerIndex(-1);
    setIsCustomerModalOpen(true);
  };

  const saleItemsPayload = useMemo(() => {
    const payload = items.map((item) => ({
      productId: item.productId,
      quantity: item.quantity,
      discount: item.discount,
      isPackagingBag: false,
    }));
    if (smallBag && smallQty > 0) {
      payload.push({ productId: smallBag.id, quantity: smallQty, discount: 0, isPackagingBag: bagsAreForPacking });
    }
    if (largeBag && largeQty > 0) {
      payload.push({ productId: largeBag.id, quantity: largeQty, discount: 0, isPackagingBag: bagsAreForPacking });
    }
    return payload;
  }, [items, smallBag, largeBag, smallQty, largeQty, bagsAreForPacking]);

  const handleCreateSale = () => {
    if (items.length === 0) return;
    setError("");
    setIsCheckoutModalOpen(true);
  };

  const confirmCheckout = () => {
    setError("");
    if (paymentMethod === "credito") {
      if (!identificationNumber.trim() || identificationNumber.trim() === "222222222222") {
        setError("Debes ingresar la identificación (CC/NIT) para venta a crédito.");
        return;
      }
      setIsCheckoutModalOpen(false);
      void confirmSale(true);
      return;
    }

    setIsCheckoutModalOpen(false);
    setIsPaymentModalOpen(true);
  };

  const confirmSale = async (skipPaymentValidation = false) => {
    if (!skipPaymentValidation && Number(amountTendered) < roundedTotal) {
      return;
    }
    setError("");
    try {
      const sale = await apiRequest<Sale>(
        "/api/sales",
        {
          method: "POST",
          body: JSON.stringify({
            items: saleItemsPayload,
            paymentMethod,
            paymentMeans: paymentMethod === "datafono" ? "tarjeta_debito" : paymentMethod,
            paymentForm: paymentMethod === "credito" ? "2" : "1",
            totalAmount: grandTotal,
            requestedDocumentType: REQUESTED_DOCUMENT_TYPE,
            saleType,
            plasticBagCount: bagsAreForPacking ? bagCount : 0,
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
      setIsCheckoutModalOpen(false);
      setAmountTendered("");
      setIdentificationNumber("");
      setCustomerName("");
      setCustomerEmail("");
      setSelectedCustomer(null);
      setSmallBagQty("0");
      setLargeBagQty("0");
      setBagsAreForPacking(true);
      setSaleType("detal");
      setCustomerLookupNotice("");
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
      <div className={`space-y-6 relative ${moduleClass}`}>
        {banner && (
          <div className={`sales-supervisor-banner ${saleType === "mayor" ? "sales-supervisor-banner-mayor" : "sales-supervisor-banner-especial"}`}>
            {banner}
          </div>
        )}
        <header className="page-header">
          <h2 className="text-xl font-semibold text-slate-900">Ventas</h2>
          <p className="text-sm text-slate-600">
            Caja rápida: siempre se emite Factura Electrónica de Venta (FEV). Si dejas el cliente en blanco, se emite a consumidor final 222222222222.
          </p>
        </header>

        <div className="dev-block-container rounded-xl bg-white p-4 shadow-sm">
          <DevBlockHeader label="lima" />
          <h3 className="text-sm font-semibold text-zinc-700">
            Crear nueva venta
          </h3>

          <div className="mt-4 flex flex-col gap-4">
            <div className="flex w-full flex-col items-stretch justify-between gap-4 lg:flex-row lg:items-end">
              <div className="grid w-full gap-4 md:grid-cols-2">
                <div>
                  <label className="mb-1 block text-xs font-medium text-zinc-500">
                    Tipo Venta
                  </label>
                  <select
                    className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                    value={saleType}
                    onChange={(e) => setSaleType(e.target.value as SaleType)}
                  >
                    <option value="detal">Detal</option>
                    <option value="mayor">Mayor</option>
                    <option value="especial">Especial</option>
                  </select>
                </div>
                <div className="flex flex-col items-end justify-end">
                  <span className="text-xs font-medium uppercase text-slate-600 tracking-wider">Total Venta</span>
                  <span className="tabular-nums text-3xl font-bold text-slate-900">
                    ${grandTotal.toLocaleString('es-CO', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                  </span>
                </div>
              </div>
            </div>

            <div className="grid gap-3 md:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-500">
                  Identificación
                </label>
                <input
                  ref={identificationInputRef}
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Cédula o NIT sin dígito de verificación (Enter)"
                  value={identificationNumber}
                  onChange={(e) => setIdentificationNumber(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === "Enter") {
                      e.preventDefault();
                      void lookupCustomerByIdentification();
                    }
                  }}
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-500">
                  Cliente
                </label>
                <input
                  ref={customerInputRef}
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Consumidor Final (Enter para buscar cliente)"
                  value={customerName}
                  onChange={(e) => setCustomerName(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === "Enter") {
                      e.preventDefault();
                      openCustomerSearch();
                    }
                  }}
                />
              </div>
            </div>
            {customerLookupNotice && (
              <p className="text-sm font-medium text-slate-800">{customerLookupNotice}</p>
            )}
            <p className="text-xs text-zinc-600">
              Enter en Identificación busca coincidencia exacta por CC o NIT, sin dígito de verificación.
              Enter en Cliente abre el buscador. El tipo de documento del cliente se toma de su ficha; consumidor final usa CC.
              Método de pago y bolsas se confirman al pulsar Registrar venta.
            </p>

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
                  Documento {electronicDocument.requestedDocumentType || REQUESTED_DOCUMENT_TYPE}: {electronicDocument.numeroDocumento} · Estado {electronicDocument.estado}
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
              <div className="mb-3">
                <input
                  ref={customerSearchInputRef}
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-zinc-900/10"
                  placeholder="Buscar cliente..."
                  value={customerSearch}
                  onChange={(e) => {
                    setCustomerSearch(e.target.value);
                    setSelectedCustomerIndex(-1);
                  }}
                  onKeyDown={(e) => {
                    if (e.key === "ArrowDown" || (e.key === "Tab" && !e.shiftKey)) {
                      e.preventDefault();
                      setSelectedCustomerIndex((prev) =>
                        prev < customers.length - 1 ? prev + 1 : 0
                      );
                    } else if (e.key === "ArrowUp" || (e.key === "Tab" && e.shiftKey)) {
                      e.preventDefault();
                      setSelectedCustomerIndex((prev) =>
                        prev > 0 ? prev - 1 : customers.length - 1
                      );
                    } else if (e.key === "Enter" && selectedCustomerIndex >= 0) {
                      e.preventDefault();
                      const customer = customers[selectedCustomerIndex];
                      if (customer) applyCustomer(customer);
                    }
                  }}
                />
              </div>
              <ul className="max-h-[300px] divide-y divide-zinc-100 overflow-y-auto">
                {customers.map((customer, index) => (
                  <li
                    key={customer.id}
                    className={`cursor-pointer px-3 py-2 hover:bg-zinc-50 ${index === selectedCustomerIndex ? "bg-zinc-100" : ""}`}
                    onClick={() => applyCustomer(customer)}
                  >
                    <div className="font-medium text-zinc-900">{customer.name}</div>
                    <div className="text-xs text-zinc-500">
                      {customer.identificationType} {customer.identificationNumber} · {(customer.priceTier ?? "Detal")}
                    </div>
                  </li>
                ))}
              </ul>
            </div>
          </div>
        )}

        {isCheckoutModalOpen && (
          <div className="fixed inset-0 z-[60] flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
            <div
              className="w-full max-w-lg rounded-xl bg-white p-6 shadow-2xl ring-1 ring-zinc-900/5"
              onKeyDown={(e) => {
                if (e.key === "Enter") {
                  e.preventDefault();
                  confirmCheckout();
                }
              }}
            >
              <h3 className="mb-4 text-lg font-bold text-zinc-900">Registrar venta</h3>
              <div className="space-y-3 text-sm text-zinc-800">
                <p><span className="text-zinc-500">Cliente:</span> {customerName.trim() || "CONSUMIDOR FINAL"}</p>
                <p>
                  <span className="text-zinc-500">Tarifa:</span>{" "}
                  <span className={isSupervisedSale(saleType) ? "rounded bg-amber-200 px-2 py-0.5 font-bold uppercase text-amber-950" : "font-semibold uppercase"}>
                    {saleType}
                  </span>
                </p>
                <p><span className="text-zinc-500">Ítems:</span> {items.length}</p>
                <p><span className="text-zinc-500">Subtotal:</span> ${itemsSubtotal.toLocaleString("es-CO", { minimumFractionDigits: 2 })}</p>
                <p><span className="text-zinc-500">Impuestos:</span> ${Math.max(0, taxesTotal).toLocaleString("es-CO", { minimumFractionDigits: 2 })}</p>
              </div>

              <div className="mt-4">
                <label className="mb-1 block text-sm font-medium text-zinc-700">Método de pago</label>
                <select
                  className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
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

              <div className="mt-4 rounded-md border border-zinc-200 p-3">
                <p className="text-sm font-semibold text-zinc-900">Bolsas para empacar la compra (generan INCB)</p>
                <label className="mt-2 flex items-center gap-2 text-sm text-zinc-800">
                  <input
                    type="checkbox"
                    checked={bagsAreForPacking}
                    onChange={(e) => setBagsAreForPacking(e.target.checked)}
                  />
                  Entregar estas bolsas para empacar la compra
                </label>
                <p className="mt-1 text-xs text-zinc-600">
                  Si desmarcas la casilla, las bolsas se cobran como mercancía: precio + IVA y sin INCB.
                  Las bolsas exentas Art. 512-16 no generan INCB.
                </p>
                <div className="mt-3 grid gap-3 md:grid-cols-2">
                  <div>
                    <label className="mb-1 block text-sm font-medium text-zinc-700">Bolsa plástica pequeña</label>
                    <input
                      className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                      type="number"
                      min="0"
                      value={smallBagQty}
                      onChange={(e) => setSmallBagQty(e.target.value)}
                    />
                    <p className="mt-1 text-xs text-zinc-600">
                      Precio ${smallBagBreakdown.subtotal.toLocaleString("es-CO")} · IVA ${smallBagBreakdown.iva.toLocaleString("es-CO")} · INCB ${smallBagBreakdown.incb.toLocaleString("es-CO")}
                      {smallBag?.isIncbExempt ? " · Exenta Art. 512-16" : ""}
                    </p>
                  </div>
                  <div>
                    <label className="mb-1 block text-sm font-medium text-zinc-700">Bolsa plástica grande</label>
                    <input
                      className="w-full rounded-md border border-zinc-200 px-3 py-2 text-sm"
                      type="number"
                      min="0"
                      value={largeBagQty}
                      onChange={(e) => setLargeBagQty(e.target.value)}
                    />
                    <p className="mt-1 text-xs text-zinc-600">
                      Precio ${largeBagBreakdown.subtotal.toLocaleString("es-CO")} · IVA ${largeBagBreakdown.iva.toLocaleString("es-CO")} · INCB ${largeBagBreakdown.incb.toLocaleString("es-CO")}
                      {largeBag?.isIncbExempt ? " · Exenta Art. 512-16" : ""}
                    </p>
                  </div>
                </div>
              </div>

              <div className="mt-4 flex justify-between border-t border-zinc-100 pt-3">
                <span className="font-medium text-zinc-700">Total</span>
                <span className="text-xl font-bold text-zinc-900">
                  ${grandTotal.toLocaleString("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                </span>
              </div>

              <div className="mt-6 flex gap-3">
                <button
                  type="button"
                  onClick={() => setIsCheckoutModalOpen(false)}
                  className="btn-secondary w-full"
                >
                  Cancelar
                </button>
                <button
                  ref={checkoutConfirmRef}
                  type="button"
                  onClick={confirmCheckout}
                  className="btn-primary w-full"
                >
                  Confirmar
                </button>
              </div>
            </div>
          </div>
        )}

        {isPaymentModalOpen && (
          <div className="fixed inset-0 z-[70] flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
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
