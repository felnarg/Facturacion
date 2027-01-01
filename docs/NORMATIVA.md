# Seguimiento normativo de Zupply

Este archivo registra las fuentes que Zupply debe revisar de forma periódica. El flujo `revision-normativa` se ejecuta cada mes y también puede lanzarse a mano.

## Fuentes oficiales

| Fuente | URL | Uso en Zupply |
| --- | --- | --- |
| Resolución DIAN 000227 de 2025 | https://normograma.dian.gov.co/dian/compilacion/docs/resolucion_dian_0227_2025.htm | Factura electrónica, documento equivalente POS, consumidor final 222222222222 |
| Página DIAN de la Resolución 000227 | https://www.dian.gov.co/normatividad/Paginas/Resolucion-000227-del-23092025.aspx | Control de vigencia y reemplazos |
| Resolución DIAN 000045 del 23-dic-2026 | https://www.dian.gov.co/ | UVT 2027 = $55.673 |
| Ley 2277 de 2022 / ET arts. 513-4 y 512-15 | https://normograma.dian.gov.co/dian/ | IBUA por 100 ml e INCB por bolsa |
| ET arts. 62, 65 y 774; NIIF PYMES secc. 13 | https://www.dian.gov.co/ | Kardex inmutable de inventarios (`StockMovements`) |
| Normograma DIAN | https://normograma.dian.gov.co/dian/ | Índice de cambios posteriores |

## Qué debe seguir cumpliendo el sistema

- Toda venta genera documento electrónico.
- La venta por defecto es FEV a consumidor final `222222222222` cuando no hay identificación en contado.
- FEV y POS admiten consumidor final en contado; el crédito exige adquirente identificado.
- El XML UBL 2.1 de consumidor final usa `schemeName="13"`, `AdditionalAccountID="2"`, `TaxLevelCode` `R-99-PN` con `listName="No aplica"` y `TaxScheme` `ZZ` / `No aplica`.
- IVA 0 %, 5 % y 19 % se conservan por producto.
- IBUA 2027 se liquida por cada 100 ml (`$0` / `$42` / `$73`) y el XML usa `BaseUnitMeasure unitCode="MLT"` + `PerUnitAmount`, no `Percent`.
- INCB se informa con `BaseUnitMeasure unitCode="94"` + `PerUnitAmount`.
- ICUI queda en 0 % por defecto en reventa; el 20 % corresponde a productores e importadores.
- UVT 2027 configurable: `$55.673`.
- El inventario registra un Kardex inmutable en `StockMovements`.
- La tirilla muestra hora de Colombia.
- Cada tenant solo ve sus documentos, productos y movimientos.

## Cuando una fuente cambia

1. Leer el cambio en la fuente oficial.
2. Actualizar `docs/MANUAL.md`.
3. Ajustar catálogo, ventas o facturación si la norma lo exige.
4. Abrir un PR hacia `main`.
