# SIMS project guide

- Smart Inventory Management System is a multi-tenant mobile-shop app using ASP.NET Core 8 MVC, Razor, Bootstrap, vanilla JS/jQuery, and MongoDB. The root `InventoryManagementSystem.sln` points to `InventoryManagementSystem/`. Paths below are relative to that app unless noted. The nested `inventorymgmt/` checkout and `scratch/` build copies are outside the source tree to edit.
- Trace `Views/<Controller>/<Action>.cshtml` → `Controllers/*Controller.cs` → `Services/` → `Repositories/` → `Data/MongoDbContext.cs`. `ViewModels/` defines screen/form contracts, `Models/` defines domain and persisted data, and `Interfaces/` defines service/repository contracts. Check inline Razor scripts, form fields, and JSON actions together when changing a screen.

## UI map

| Views folder | What lives there |
| --- | --- |
| `Landing`, `Account`, `Subscription` | Public home, features, pricing, policies, contact, registration/OTP and checkout; login, reset and profile; current plan and license renewal. `/` starts at `Landing/Index`. |
| `Home`, `Product`, `Category`, `Imei` | Shop dashboard; catalog list, create/edit and specs details; categories; physical-device registry and IMEI timeline. Product forms also call online spec lookup. |
| `Stock`, `Sales` | Quantity and single/batch IMEI intake, stock out, adjustments, history, valuation and analytics; POS (`Sales/Create`), invoice list/edit, print view, PDF and email. |
| `Customer`, `Return`, `Exchange`, `Repair` | Customer directory and history, customer refunds, trade-ins and repair tickets. The last three put workflow forms and modals in `Index.cshtml`. |
| `Supplier`, `SupplierOrder`, `PurchaseReturn`, `SupplierDashboard` | Shop-side supplier directory, purchase order create/review/details, and supplier return create/ship/cancel. The supplier portal has its own catalog, stock, orders, return claims, damaged products, stats and profile. |
| `Report`, `InventoryAlert`, `Settings`, `SystemLog`, `Admin`, `User` | Report previews/exports, alert settings and email logs, shop configuration, audit logs, and separate administrator/staff management. |
| `PlatformAdmin` | SuperAdmin console for tenants, plans, approvals, payments/recovery, inquiries, policies and maintenance. |

- `Views/_ViewStart.cshtml` selects `Shared/_Layout.cshtml`. `_ViewImports.cshtml` supplies tag helpers and the permission service. `_Layout.cshtml` owns public and role-specific shells, navigation and asset order. `_PublicPreFooterCta.cshtml` is the public CTA partial. Login, password recovery and maintenance pages can use standalone layouts.
- `wwwroot/css/site.css` holds shared UI and theme tokens. `public-saas.css` and `home-ecom.css` style public pages, `login.css` styles sign-in. In `wwwroot/js/`, `app.js` handles navigation, notifications, toasts and live permission sync. `site.js` handles theme, modal forms and input validation. `systemlog-modal.js` renders audit details.

## Constraints and local checks

- Show proposed code changes before editing files and wait for approval so I can verify that the changes are valid and match my expectations. Keep fixes and new features efficient, readable, and maintainable. Reuse existing logic and avoid unnecessary complexity.
- `PermissionAuthorizeFilter` enforces server-side access, plan features, license status and maintenance. The layout uses `PermissionService` and `FeatureCatalogService` for navigation. Preserve tenant scope through `TenantContext` and `BaseRepository`, especially when querying MongoDB directly.
- Keep product/variant quantities, physical `Device` status and `StockTransaction` history consistent. Check `StockService` and the sale, return or supplier workflow that calls it. Customer refunds and supplier purchase returns are separate workflows.
- From the repo root run `dotnet build InventoryManagementSystem.sln` or `dotnet run --project InventoryManagementSystem` (launch profile `http://localhost:5094`). `Program.cs` loads configuration, requires a MongoDB connection string, and initializes indexes and seed data. See root `README.md` and app `.env.example` for setup. `ProductEditTest/` is a MongoDB diagnostic console outside the solution.

## Issues found in source review

The findings below were traced in the source. Runtime verification against MongoDB is pending.

- **Editing an invoice releases sold phones back into inventory.** `SalesController.Edit` rebuilds line items without device IDs or IMEIs. `SalesService.UpdateSaleAsync` marks the original devices `InStock` and replaces the invoice lines with the rebuilt list, so even a customer-detail edit can release the devices and remove their invoice links.
- **A failed invoice edit can still change inventory.** `SalesService.UpdateSaleAsync` reverses the original stock deductions and device statuses before it validates the replacement quantities. An insufficient-stock error can leave the original invoice and the changed inventory out of sync.
- **POS sales can leave variant stock unchanged.** `SalesService.CreateSaleAsync` calls `StockService.StockOutAsync` without variant or color details. `AdjustStockAsync` can record the stock-out and return success even when no variant matches and the quantity stays the same.
- **A restocked customer return can leave the phone marked `Sold`.** `ReturnService.ProcessReturnAsync` sets the device to `InStock`, then calls `UpdateAsync` with the previously loaded device, which still holds the old status. `BaseRepository.UpdateAsync` replaces the document, restoring the old status while the product count increases.
- **Accessory returns can exceed the sold quantity or close a line early.** `ReturnService.ProcessReturnAsync` restocks the requested quantity without checking how many units remain returnable. It sets `IsReturned` on the entire invoice line even after a partial return, preventing staff from selecting that line again in the return form.
- **Supplier order sync can mark stock received without adding it.** When `SupplierOrderService.SyncDeliveredOrdersToShopCatalogAsync` matches an unsynced delivered order to an existing shop product, the existing-product branch generally skips adding the delivered quantity. The service still sets `AdminStockIngested`, so later syncs skip the order.
- **Manual stock adjustment can report success without changing variant stock.** `StockController.Adjust` calls `AdjustStockAsync` without variant or color details. For a product with variants, the service can log the requested movement and leave the quantity unchanged.
- **Duplicate IMEIs on single intake.** `StockService.StockInDeviceAsync` checks IMEI1 and IMEI2 against existing devices before insert, so an unused value can pass in both fields. MongoDB indexes the fields separately. Try the same unused IMEI in both fields on `Stock/StockIn` and compare the batch path, which checks both against one set.
- **Device and stock writes can diverge.** `StockService.StockInDeviceAsync` and `StockOutDeviceAsync` persist the device change first and ignore the boolean result of `AdjustStockAsync`. Stock-out also reports success when the linked product is missing. Check device status, product quantity and transaction history together when reproducing.
