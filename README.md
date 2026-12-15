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
| Sistemas | `Erp.Services.Systems` | Auditoría, configuración global, integraciones, jobs |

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
│   ├── docker-compose.yml          # SQL Server, Postgres, RabbitMQ, Redis, Evolution API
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

Ver `docs/` para el detalle de arquitectura, modelo multi-empresa y roadmap.
