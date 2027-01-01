# Seguimiento normativo de Zupply

Este archivo registra las fuentes que Zupply debe revisar de forma periódica. El flujo `revision-normativa` se ejecuta cada mes y también puede lanzarse a mano.

## Fuentes oficiales

| Fuente | URL | Uso en Zupply |
| --- | --- | --- |
| Resolución DIAN 000227 de 2025 | https://normograma.dian.gov.co/dian/compilacion/docs/resolucion_dian_0227_2025.htm | Factura electrónica, documento equivalente POS, consumidor final 222222222222 |
| Página DIAN de la Resolución 000227 | https://www.dian.gov.co/normatividad/Paginas/Resolucion-000227-del-23092025.aspx | Control de vigencia y reemplazos |
| Normograma DIAN | https://normograma.dian.gov.co/dian/ | Índice de cambios posteriores |

## Qué debe seguir cumpliendo el sistema

- Toda venta genera documento electrónico.
- La venta por defecto es POS a consumidor final `222222222222` cuando no hay identificación.
- La FEV exige adquirente identificado y no admite `222222222222`.
- IVA 0 %, 5 % y 19 % se conservan por producto.
- INC, IBUA, ICUI e INCB se calculan cuando aplican.
- La tirilla muestra hora de Colombia.
- Cada tenant solo ve sus documentos.

## Cuando una fuente cambia

1. Leer el cambio en la fuente oficial.
2. Actualizar `docs/MANUAL.md`.
3. Ajustar catálogo, ventas o facturación si la norma lo exige.
4. Abrir un PR hacia `main`.
