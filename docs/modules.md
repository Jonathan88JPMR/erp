# Detalle funcional de módulos

## 1. Identity (`Erp.Services.Identity`)

- Login, refresh tokens rotatorios, recuperación de contraseña.
- Usuarios, roles, permisos granulares por módulo (`modulo.entidad.accion`);
  administración completa vía `UsersController`/`RolesController` (crear,
  activar/desactivar, reset de contraseña, asignar roles, permisos por rol).
- Asignación usuario↔empresas (un usuario puede operar N empresas).
- Agregados: `User`, `Role`, `Permission`, `UserTenantAccess`.

## 2. Tenant (`Erp.Services.Tenant`)

- Empresas (tenant), sucursales, moneda, zona horaria, plan fiscal.
- `SectorTemplate` por rubro: inmobiliaria, retail, servicios, manufactura, construcción.
- Feature flags y parámetros por empresa (`custom_fields`, numeradores, logos).
- Agregados: `Company`, `Branch`, `SectorTemplate`, `CompanySetting`.

## 3. Contabilidad (`Erp.Services.Accounting`)

- Plan de cuentas jerárquico multi-empresa, centros de costo.
- Asientos contables (doble partida), asientos automáticos desde eventos
  (`InvoiceIssued`, `PaymentReceived`, `PurchaseOrderReceived`,
  `CostOfGoodsSold`, `EmployeePayrollClosed`).
- Libros mayor/diario, balance, estado de resultados, cierres de período
  (`AccountingPeriod` bloquea asientos del período cerrado).
- Agregados: `Account`, `JournalEntry`, `JournalLine`, `AccountingPeriod`, `CostCenter`, `FixedAsset`.

## 4. Finanzas (`Erp.Services.Finance`)

- Cuentas por cobrar/pagar, vencimientos, aging.
- Imputación de cobros a CxC por documento (`PaymentAllocation`), con cascada
  por antigüedad para el excedente.
- Presupuestos por centro de costo, control de ejecución.
- Flujo de caja proyectado, indicadores financieros.
- Agregados: `Receivable`, `Payable`, `PaymentAllocation`, `Budget`, `Project`, `ExchangeRate`.

## 5. Logística (`Erp.Services.Logistics`)

- Productos/servicios, almacenes, stock por ubicación, kardex.
- Compras: requisición → orden → recepción → factura.
- Transferencias entre almacenes (`WarehouseTransfer`: despacho valorizado →
  tránsito → recepción en el destino), ajustes de inventario, valorización
  (PEPS/UEPS/promedio configurable por empresa vía `InventoryLayer` +
  `costingMethod` en `Company.Parameters`).
- Agregados: `Product`, `Warehouse`, `StockItem`, `PurchaseOrder`, `StockMovement`,
  `InventoryLayer`, `WarehouseTransfer`.

## 6. Recursos Humanos (`Erp.Services.HR`)

- Empleados, contratos, organigrama, cargos.
- Planillas: sueldos, bonos, descuentos, aportes, planillas por período.
- Asistencia, vacaciones (`VacationRequest` con saldo anual y aprobación que
  marca asistencia), permisos, evaluaciones de desempeño.
- Conceptos de planilla configurables por país (`PayrollConcept`:
  ingreso/descuento/aporte, % del sueldo o monto fijo, aplicados en `generate`).
- Publica `EmployeePayrollClosed` → contabiliza provisiones y pago.
- Agregados: `Employee`, `Contract`, `Payroll`, `PayrollLine`, `Attendance`,
  `VacationRequest`, `PayrollConcept`.

## 7. Tesorería (`Erp.Services.Treasury`)

- Bancos y cuentas bancarias, cajas chicas.
- Pagos y cobranzas, cheques, transferencias, conciliación bancaria.
- Integración con Finance (aplica pagos a CxC por documento vía `receivableId`
  o en cascada por antigüedad) y Accounting (asientos).
- Agregados: `BankAccount`, `BankMovement`, `Payment`.

## 8. CRM Inmobiliario (`Erp.Services.CRM`)

- Clientes/leads, pipeline de ventas, actividades, cotizaciones.
- **Inmobiliaria**: propiedades (tipo, ubicación, precio, estado), proyectos,
  reservas, ventas, agentes/comisiones.
- **WhatsApp (Evolution API)**: enviar/recibir mensajes y media (imagen, audio,
  video, documento), historial por cliente, asignación a agentes
  (`assign`/`unassign` → `NotificationRequested`), notas automáticas en el timeline.
- Publica `InvoiceIssued`/`PropertyReserved` → Finance/Accounting.
- Agregados: `Customer`, `Lead`, `Property`, `Opportunity`, `WhatsAppConversation`, `WhatsAppMessage`.

## 9. Sistemas (`Erp.Services.Systems`)

- Auditoría centralizada (consume `EntityChangedAudit` de todos los servicios).
- Parámetros globales, integraciones externas (SUNAT/OSE si aplica), jobs.
- Salud del sistema, logs, notificaciones in-app (consume `NotificationRequested`
  de cualquier servicio; dirigidas o broadcast) con reenvío por email vía SMTP
  (`Smtp:*`; Mailpit en docker-compose para desarrollo, UI en `:8025`).
- Agregados: `AuditLog`, `IntegrationEndpoint`, `ScheduledJob`, `Notification`.

## Matriz de interacción típica (venta inmobiliaria)

1. CRM: cliente reserva propiedad → `PropertyReserved`.
2. CRM emite venta/factura → `InvoiceIssued` → Accounting (asiento venta),
   Finance (CxC).
3. Treasury registra cobro → `PaymentReceived` → Finance aplica CxC,
   Accounting asiento banco, CRM actualiza estado.
4. HR cierra planilla → `EmployeePayrollClosed` → Accounting provisión,
   Treasury pago programado.
