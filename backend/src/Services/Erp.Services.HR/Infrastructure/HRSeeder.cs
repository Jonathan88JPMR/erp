using Erp.Services.HR.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.HR.Infrastructure;

/// <summary>Datos iniciales de desarrollo: empleados, contratos y conceptos de planilla (PE).</summary>
public static class HRSeeder
{
    public static readonly Guid DemoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(HRDbContext db)
    {
        if (!await db.SafetyTrainings.AnyAsync())
        {
            db.SafetyIncidents.Add(new SafetyIncident
            {
                EmployeeName = "Ana Torres", Type = "Incidente", Severity = "Leve",
                Description = "Resbalón en pasillo del almacén sin lesiones",
                Location = "Almacén Central", TenantId = DemoTenantId
            });
            db.SafetyTrainings.Add(new SafetyTraining
            {
                Title = "Uso correcto de EPP", Topic = "Equipos de protección personal",
                ScheduledAtUtc = DateTime.UtcNow.AddDays(7), TrainerName = "Seguridad SAC",
                TenantId = DemoTenantId
            });
            await db.SaveChangesAsync();
        }

        if (!await db.JobOpenings.AnyAsync())
        {
            var plaza = new JobOpening
            {
                Title = "Vendedor senior", Department = "Comercial", Positions = 2,
                Salary = 3500m, Description = "Manejo de cartera de clientes corporativos",
                TenantId = DemoTenantId
            };
            db.JobOpenings.Add(plaza);
            await db.SaveChangesAsync();
            db.Candidates.AddRange(
                new Candidate { JobOpeningId = plaza.Id, Name = "Pedro Salinas", Email = "psalinas@mail.com", Phone = "999111222", Stage = "Interview", Notes = "Buena entrevista técnica", TenantId = DemoTenantId },
                new Candidate { JobOpeningId = plaza.Id, Name = "Juana Ríos", Email = "jrios@mail.com", Stage = "Screening", TenantId = DemoTenantId },
                new Candidate { JobOpeningId = plaza.Id, Name = "Marco Luna", Email = "mluna@mail.com", Stage = "Applied", TenantId = DemoTenantId });
            await db.SaveChangesAsync();
        }

        if (!await db.PerformanceReviews.AnyAsync())
        {
            var empleado = await db.Employees.FirstOrDefaultAsync();
            if (empleado is not null)
            {
                db.PerformanceReviews.Add(new PerformanceReview
                {
                    EmployeeId = empleado.Id, Period = "2025-S2", Score = 82,
                    Goals = "Cumplir cuota trimestral de ventas; liderar migración al nuevo CRM",
                    Comments = "Desempeño sólido, supera objetivos de ventas",
                    Reviewer = "Gerencia", TenantId = DemoTenantId
                });
                await db.SaveChangesAsync();
            }
        }

        if (await db.Employees.AnyAsync())
            return;

        var empleados = new[]
        {
            new Employee { FirstName = "Ana", LastName = "Torres", Email = "ana.torres@erp.local", Position = "Gerente de Ventas", HireDate = DateTime.UtcNow.AddYears(-3), Salary = 8500m, TenantId = DemoTenantId },
            new Employee { FirstName = "Luis", LastName = "Mendoza", Email = "luis.mendoza@erp.local", Position = "Contador", HireDate = DateTime.UtcNow.AddYears(-2), Salary = 4500m, TenantId = DemoTenantId },
            new Employee { FirstName = "Rosa", LastName = "Chávez", Email = "rosa.chavez@erp.local", Position = "Asistente administrativa", HireDate = DateTime.UtcNow.AddMonths(-8), Salary = 1800m, TenantId = DemoTenantId },
        };
        db.Employees.AddRange(empleados);

        foreach (var e in empleados)
            db.Contracts.Add(new Contract
            {
                EmployeeId = e.Id,
                StartDate = e.HireDate,
                Salary = e.Salary,
                Position = e.Position,
                TenantId = DemoTenantId
            });

        db.PayrollConcepts.AddRange(
            new PayrollConcept { Name = "ONP", Kind = "Descuento", Calculation = "Percent", Value = 13m, Country = "PE", TenantId = DemoTenantId },
            new PayrollConcept { Name = "EsSalud", Kind = "Aporte", Calculation = "Percent", Value = 9m, Country = "PE", TenantId = DemoTenantId },
            new PayrollConcept { Name = "Asignación familiar", Kind = "Ingreso", Calculation = "Fixed", Value = 102.5m, Country = "PE", TenantId = DemoTenantId });

        await db.SaveChangesAsync();
    }
}
