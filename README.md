# Food Haven ERP (.NET 10) - Costing & Profit Edition

Includes the existing restaurant website, split login, food item management, multi-item POS, VAT/discount, kitchen, payment recording, printable bill, chart of accounts, expense vouchers, trial balance, and profit & loss.

## New costing features
- Making Cost and Selling Price per food item, live profit and margin preview.
- The POS saves `UnitMakingCost` with each order line, so later changes to food costs do not change the historical order's cost.
- When a served order is marked paid, it posts sales and VAT plus Dr Cost of Goods Sold (5100) / Cr Food Cost Clearing (1200) in the same transaction.
- Profit & Loss includes COGS and operating expenses. Dashboard: Net Sales - Making Cost - Operating Expenses.
- The Food Cost Clearing account is a simplified placeholder. It is not a complete inventory or recipe-costing system. Do not also post the same making costs as operating expense vouchers.

## Setup
1. Install .NET 10 SDK and open `FoodHavenERP.sln` in a compatible Visual Studio.
2. Set `ConnectionStrings:DefaultConnection` in `appsettings.json`.
3. For an **existing** FoodHavenERP database, back it up and run `Database/Upgrade_MakingCost.sql` before starting. Previous VAT/payment/accounting upgrades must already be present. EF Core `EnsureCreated()` does not migrate existing tables.
4. For a **fresh** empty database, `EnsureCreated()` creates all tables on startup.
5. Set environment variables `FOODHAVEN_ADMIN_USER` and `FOODHAVEN_ADMIN_PASSWORD` before first run. For example in PowerShell: `$env:FOODHAVEN_ADMIN_USER="admin"` and `$env:FOODHAVEN_ADMIN_PASSWORD="choose-a-long-unique-password"`. Run `dotnet run` in the same session.
6. Browse `/Account/Login`, add foods with actual making costs, create an order, set Served, record payment, and view Accounting > Profit & Loss.

## Limitations
- Historic orders without cost snapshots remain at zero until reconciled; the upgrade does not guess past costs.
- Card/mobile payments are recorded only, not processed by an external gateway.
- VAT rate is supplied by the user; verify local tax rules.
- P&L is simplified: no inventory purchases, stock reconciliation, accruals, refunds, or depreciation.
- Production deployment requires additional security, audit logs, accounting controls, backups, and testing.
- Compilation could not be run here because .NET SDK is not installed. Razor directive formatting and embedded JS syntax were checked.
