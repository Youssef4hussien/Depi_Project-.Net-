# Phase 3: attendant gate and invoices

Needs phase 1 and phase 2 already installed.

- Services/InvoiceService.cs (new), Services/SessionService.cs (updated: empty search lists open reservations)
- Controllers/SessionController.cs, Controllers/InvoiceController.cs
- Views/Session/Index.cshtml, Views/Invoice/My.cshtml, Views/Invoice/Details.cshtml
- Models/ViewModels/StaffViewModels.cs, wwwroot/css/invoice.css
- Program.cs (registers IInvoiceService)

Routes: /Session, /Invoice/My, /Invoice/Details/1
