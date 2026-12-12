# Phase 4: admin pages

Needs phases 1 to 3 already installed.

- Services: GarageAdminService (garages, floors, sections, spots, pricing), ReportService
- Controllers: GarageController, PricingController, ReportsController, StaffController
- Views: Garage (Index, Form, Manage, EditSlot), Pricing/Index, Reports/Index, Staff/Index
- Models/ViewModels/AdminViewModels.cs, wwwroot/css/admin.css
- Program.cs (registers the two services, uses one culture for numbers)

Routes: /Garage, /Garage/Manage/1, /Pricing, /Reports, /Staff
