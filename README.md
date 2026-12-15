# ERP Empresarial — Multiempresa, Multi-rubro

ERP modular basado en **microservicios** con **.NET 9** (backend) y **Angular** (frontend),
multi-motor de base de datos (**SQL Server / PostgreSQL**), e integración con **WhatsApp**
vía **Evolution API** para el módulo CRM (rubro inmobiliario).

## Módulos

| Módulo | Servicio | Responsabilidad |
|---|---|---|
| Identidad | `Erp.Services.Identity` | Autenticación JWT, usuarios, roles, permisos |
| Tenant | `Erp.Services.Tenant` | Empresas, sucursales, rubros/sectores, configuración por empresa |
| Contabilidad | `Erp.Services.Accounting` | Plan de cuentas, asientos, libros, cierres, reportes fiscales |
| Finanzas | `Erp.Services.Finance` | Presupuestos, flujo de caja, cuentas por pagar/cobrar, indicadores |
| Logística | `Erp.Services.Logistics` | Inventario, compras, almacenes, distribución, proveedores |
| RRHH | `Erp.Services.HR` | Empleados, planillas, asistencia, contratos, evaluaciones |
| Tesorería | `Erp.Services.Treasury` | Bancos, conciliación, pagos, cobranzas, movimientos de caja |
| CRM | `Erp.Services.CRM` | Clientes, leads, pipeline, propiedades (inmobiliaria), WhatsApp |
| Ventas | `Erp.Services.Sales` | Cotizaciones, pedidos, comprobantes electrónicos (SUNAT), POS |
| Sistemas | `Erp.Services.Systems` | Auditoría, notificaciones (in-app + email), aprobaciones, jobs |

## Arquitectura

```
┌─────────────┐      ┌──────────────────┐      ┌──────────────────────┐
│  Angular     │ ───▶ │  API Gateway     │ ───▶ │  Microservicios      │
│  (SPA)       │      │  (YARP)          │      │  .NET 9 / EF Core    │
└─────────────┘      └──────────────────┘      └──────────┬───────────┘
                                                          │
                            ┌──────────────┬──────────────┼──────────────┐
                            ▼              ▼              ▼              ▼
                       SQL Server /   RabbitMQ       Redis          Evolution API
                       PostgreSQL    (eventos)    (cache)         (WhatsApp)
```

- **API Gateway (YARP)**: punto único de entrada, routing, rate limiting, auth.
- **Event Bus (RabbitMQ + MassTransit)**: comunicación asíncrona entre servicios.
- **Multi-tenancy**: `TenantId` en cada agregado + EF Core global query filters;
  middleware resuelve el tenant desde el JWT/header.
- **Multi-motor BD**: `Database:Provider = SqlServer | Postgres` por servicio/empresa.
- **Multi-rubro**: catálogo de plantillas por sector (inmobiliaria, retail, servicios,
  manufactura) que configura plan de cuentas, workflows, campos y módulos activos.

## Estructura

```
erp/
├── backend/
│   ├── Erp.sln
│   ├── docker-compose.yml          # SQL Server, Postgres, RabbitMQ, Redis, Evolution API,
│   │                               # Jaeger (trazas), Mailpit (buzón email demo)
│   └── src/
│       ├── ApiGateway/             # YARP reverse proxy
│       ├── BuildingBlocks/
│       │   ├── Erp.SharedKernel/       # Entity, AggregateRoot, IDomainEvent, Result, tenancy
│       │   └── Erp.Infrastructure/     # DbContextBase, TenantMiddleware, provider switch, IEventBus
│       └── Services/
│           ├── Erp.Services.Identity/
│           ├── Erp.Services.Tenant/
│           ├── Erp.Services.Accounting/
│           ├── Erp.Services.Finance/
│           ├── Erp.Services.Logistics/
│           ├── Erp.Services.HR/
│           ├── Erp.Services.Treasury/
│           ├── Erp.Services.CRM/
│           ├── Erp.Services.Sales/
│           └── Erp.Services.Systems/
├── frontend/                       # Angular app
└── docs/                           # arquitectura, módulos, multi-tenancy, roadmap
```

## Quick start

```bash
# Infraestructura
cd backend && docker-compose up -d

# Backend (cada servicio es independiente)
dotnet run --project src/Services/Erp.Services.Identity

# Frontend
cd frontend && npm install && ng serve
```

## Demo

Con `docker-compose up -d` todo el stack queda levantado con datos de ejemplo
(empresa "Inmobiliaria Demo S.A.C.", plan de cuentas, productos con stock,
clientes, propiedades, empleados y cuentas bancarias):

| Recurso | URL / credenciales |
|---|---|
| Frontend | http://localhost:4200 |
| API Gateway | http://localhost:5000 |
| Usuarios demo | `admin`/`admin123` (rol Administrador), `vendedor`/`vendedor123` |
| Trazas (Jaeger) | http://localhost:16686 |
| Buzón email (Mailpit) | http://localhost:8025 |
| RabbitMQ (management) | http://localhost:15672 (`erp`/`erp`) |

Los emails que generan las notificaciones se capturan en Mailpit — no llegan a
destinatarios reales. Para SMTP real: `Smtp:Host/Port/User/Password` en el
servicio Systems.

Ver `docs/` para el detalle de arquitectura, modelo multi-empresa y roadmap.
