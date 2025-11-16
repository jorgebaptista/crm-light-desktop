# CRMLight - User Workflows & Scenarios

> **Purpose**: Step-by-step user journeys showing exactly what happens when you interact with the application.
> Written from the user's perspective: "I click X, then Y happens, then I see Z."

**Last Updated**: 2025-10-31  
**Status**: Draft for Review



**IMPORTANT**: All financial operations in CRMLight create **Transaction** records, which are the source of truth for the Balance page. Transactions are created **independently of receipts**—even when no receipt is generated, a transaction MUST exist.

## Operations That ALWAYS Create Transactions

| Operation | Transaction Type | Receipt? | Notes |
|-----------|-----------------|----------|-------|
| **Membership Renewal** | QuotaPayment | ✅ Always | Receipt + Transaction created together |
| **Event Participant** | EventIncome | ⚠️ Optional | Transaction ALWAYS created, receipt optional |
| **Event Lancamento (Income)** | EventIncome | ⚠️ Optional | Transaction ALWAYS created |
| **Event Lancamento (Expense)** | EventExpense | ❌ Never | Expense transactions rarely have receipts |
| **Equipment Sale** | EquipmentSale | ⚠️ Optional | Transaction ALWAYS created, receipt optional |
| **Equipment Stock** | ❌ None yet | ❌ Never | TODO: Cost tracking not implemented |

### Key Principles

1. **Transactions ≠ Receipts**: A transaction can exist without a receipt (e.g., event expenses, participant income)
2. **Balance Source**: Balance page calculates from `Transactions` table, NOT from receipts
3. **Receipt Voiding**: Voiding a receipt MUST also void its linked transaction
4. **Missing Transactions = Invisible Money**: If a transaction isn't created, that income/expense won't appear in Balance

### ✅ Test Coverage

All critical transaction creation scenarios are validated by integration tests in `CRMLight.Tests/Integration/TransactionCreationWorkflowTests.cs`:

- ✅ **Event Participant**: Transaction created even without receipt (`EventParticipant_AlwaysCreatesTransaction_EvenWithoutReceipt`)
- ✅ **Event Lancamento (Income)**: Transaction created for income (`EventLancamento_IncomeOnly_AlwaysCreatesTransaction`)
- ✅ **Event Lancamento (Expense)**: Transaction created for expense (`EventLancamento_ExpenseOnly_AlwaysCreatesTransaction`)
- ✅ **Event Lancamento (Both)**: TWO transactions created when both income and expense present (`EventLancamento_BothIncomeAndExpense_CreatesTwoTransactions`)
- ✅ **Equipment Sale**: Transaction created even without receipt (`EquipmentSale_AlwaysCreatesTransaction_EvenWithoutReceipt`)
- ✅ **Equipment Sale (Free)**: No transaction for zero-price items (`EquipmentSale_ZeroPrice_DoesNotCreateTransaction`)
- ✅ **Transaction Voiding**: Voided transactions preserved for audit (`VoidingTransactions_MarksAsVoided_PreservesForAudit`)

**All 7 tests passing** ✅ (Last verified: 2025-01-XX)


## Table of Contents

1. [Socios (Members)](#2-socios-members)
2. [Clientes (Clients)](#3-clientes-clients)
3. [Recibos (Receipts)](#6-recibos-receipts)
4. [Balanço (Balance)](#7-balanço-balance)
5. [Definições (Settings)](#8-definições-settings)

---

## 1. Home (Dashboard)

### Workflow 1.1: View Dashboard on App Launch

**As a user, when I open the app:**

1. I see the CRM Light logo and "Dashboard - Cool Runners" title at the top
2. Below that, I see 4 colorful KPI cards showing:
   - Active Members (green) with a progress bar
   - Events This Month (orange) with a progress bar
   - Current Balance (blue) in euros with a progress bar
   - Growth (cyan) as a percentage with a progress bar
3. While loading, I see skeleton loaders/spinners in place of the numbers
4. Within 2 seconds, the actual numbers appear
5. Below the KPIs, I see 3 action cards:
   - "Members Management" with "View Members" button
   - "Clients Management" with "View Clients" button
   - "Events" with "View Events" button
6. In the "Recent Activity" section, I see a summary text like "System loaded with 25 active members and 3 events this month"
7. In the "Financial Summary" sidebar, I see:
   - Entries This Month: €1,250.00
   - Expenses This Month: €340.00
   - Total Balance: €910.00 (in bold)
   - "View Details" button
8. At the bottom, I see birthday notifications:
   - "Birthdays Today" with cake icon chips for each person
   - "Upcoming Birthdays" with chips showing "João - In 3 Days (15/11)"

**When I click on a birthday chip:**

- The app navigates to /socios
- The birthdays filter is active
- The person's row is highlighted/focused

**When I click "View Details" in Financial Summary:**

- The app navigates to /balanco (Balance page)

**When I click "View Members":**

- The app navigates to /socios (Members page)

### Workflow 1.2: Reset Database (Development Only)

**As a developer, when I want to reset the database:**

1. I scroll to the bottom of the dashboard
2. I see a red-bordered section with warning: "Developer Tools (TEMPORARY)"
3. I click the red "RESET LOCAL DATABASE" button
4. A dialog appears with title "⚠️ RESET DATABASE"
5. The dialog shows a scary warning message listing what will happen:
   - Delete ALL local database files
   - Create fresh empty database
   - Upload new empty database to Google Drive (replacing old one)
   - "This action CANNOT be undone!"
6. I see two buttons: "YES, RESET EVERYTHING" (red) and "Cancel"
7. I click "YES, RESET EVERYTHING"
8. The button changes to show a spinner and text "Resetting Database..."
9. After 2-3 seconds:
   - A green snackbar appears: "Database reset complete! New empty database created."
   - The dashboard reloads
   - All KPI cards now show "0"
   - No birthdays appear
   - The button becomes clickable again

**If I click "Cancel":**

- The dialog closes
- Nothing is deleted
- The dashboard remains unchanged

---

## 2. Socios (Members)

> **Note**: Socios are stored in the unified `Person` table with `Status = Socio`. The /socios page shows people with `Status = Socio` and also those with `Status = Inactive` (recently suspended). This allows the same person to be promoted from Cliente → Socio without losing their transaction history, and ensures all current and recently suspended members are visible for reactivation.

### Workflow 2.1: View Members List

**As a user, when I navigate to /socios:**

1. I see the page title "Members Management" with subtitle "Manage member information"
2. I see a search bar with placeholder "Search by name, email, phone, NIF..."
3. I see a count like "Showing 18 of 28 members (including 3 inactive)"
4. I see a birthday filter toggle switch at the top right (cake icon)
5. Below, I see a table with columns: ID, Full Name, Birth Date, Phone, Fee Due Date, Status, Actions
6. Each row shows:
   - ID with a "+" expand icon
   - Member name (bold)
   - Birth date in format dd/MM/yyyy
   - Phone number
   - Fee due date as a colored chip (green for active, orange/red for overdue)
   - Status chip (green "Socio" for active, orange/red "Inactive" for suspended members)
   - Action buttons: Edit (pencil), Delete (trash)
7. **Inactive members** (those with expired quotas beyond the 30-day grace period) appear with:
   - Orange or red "Inactive" status chip showing days overdue
   - Their quota due date highlighted in red
   - Full transaction history preserved
8. Members with birthdays today show a cake icon 🎂 next to their name
9. The table is sorted with birthday members at the top, then by name
10. Pagination controls appear at the bottom (15 members per page)

**Note**: The Socios page now shows BOTH active members (Status = Socio) AND inactive members (Status = Inactive) who were automatically suspended due to overdue quotas. This allows staff to see all current and recently suspended members in one place and take action to reactivate them if needed.

**When I type in the search box:**

- As I type "João", the table instantly filters to show only matching members
- The count updates: "Showing 3 members"
- All other members disappear

**When I click a column header (e.g., "Full Name"):**

- The table re-sorts alphabetically by that column
- An arrow icon appears next to the header showing sort direction

**When I toggle the birthday filter switch:**

- The table filters to show only members with birthdays this week
- An info alert appears: "Birthday filter active - showing only members with birthdays this week"
- The count updates accordingly
- The switch icon changes to a cake

**When I toggle it off again:**

- The filter clears
- The full list returns
- The alert disappears

### Workflow 2.2: Add New Member

**As a user, when I want to add a new member:**

1. I click the blue "Add Member" button (with person-add icon) at the top right
2. A dialog slides in with title "Add Member"
3. I see a form with fields:
   - Full Name* (required, outlined input)
   - Birth Date (date picker)
   - Email (with validation icon)
   - Phone
   - NIF (tax number)
   - Citizen Card
   - Address
   - IBAN
4. I type "João Silva" in Full Name
5. I click the Birth Date field and select 15/03/1985
6. I type `joao@example.com` in Email
   - As I type, I see validation
   - If invalid (e.g., "joao@"), a red error appears: "Invalid email format"
   - When valid, a green checkmark appears
7. I type "912345678" in Phone
8. I type "123456789" in NIF
   - If I type only 8 digits, an error appears: "NIF must be 9 digits"  (doesnt work)
9. I leave Address and IBAN empty (optional)
10. I click the red "Save" button at the bottom
11. The button shows a spinner briefly
12. A green snackbar appears at top: "Person saved successfully"
13. The Add Member dialog closes
14. A membership setup dialog opens automatically: "Set Membership for João Silva"
15. I see membership configuration form:
    - Quota Type: Dropdown [Semestral (6 months), Annual (12 months), Bianual (24 months)] - defaults to Annual
    - Amount: €50.00 (pre-filled from settings, editable)
    - Reference: "Quota Annual 2025" (editable)
    - Start Date Toggle: "Use custom start date" (OFF by default - starts from today)
    - Start Date: Today's date (only editable if toggle is ON)
    - Preview: "Membership due date: 29/10/2026" (calculated: today + 12 months)
16. I confirm the defaults (Annual, €50.00, starting today)
17. I click "Generate Receipt"
18. Behind the scenes:
    - Person is promoted to Socio status
    - Membership fields populated: DataAdesao (today), TipoQuota (Annual), DataVencimentoQuotas (today + 12 months), ValorQuotas (€5000 cents)
    - First receipt is generated and uploaded to Google Drive
    - Transaction created (Type: QuotaPayment)
19. After 2-3 seconds:
    - Snackbar appears: "Membership activated! Receipt saved to D:\Recibos\CoolRunners_2025_123.pdf"
    - Another dialog opens: "Receipt Generated - Do you want to open it?"
    - I click "Open" to view the PDF or "Close" to continue
20. The membership dialog closes
21. The members table refreshes and João Silva appears with:
    - Status: Socio (green chip)
    - Fee Due Date: 29/10/2026 (green chip)
    - All membership fields populated
22. The count updates: "Showing 16 of 26 members"

**If I click "Cancel" instead:**

- The dialog closes immediately
- No member is created
- The list remains unchanged

**If I try to save without Full Name:**

- The Save button is disabled (greyed out)
- OR an error appears: "Full Name is required"

### Workflow 2.3: View Member Details (Expandable)

**As a user, when I want to see more details about a member:**

1. I click anywhere on João Silva's row (or the "+" icon in the ID column)
2. The row expands smoothly, revealing a detailed card below. Any other expanded rows collapse automatically.
3. I see several sections:

**Personal Information Section:**

- Citizen Card: 12345678 9 ZZ1 (or "N/A")
- NIF: 123456789
- Email: `joao@example.com`
- Address: Rua Example, 123 (or "N/A")

**Financial Information Section:**

- IBAN: PT50 0000 0000 0000 0000 0000 0 (monospace font)
- Next to IBAN, a small copy icon button
- When I hover over the copy button, tooltip shows "Copy to clipboard"
- When I click it:
  - The IBAN is copied to my clipboard
  - A snackbar appears: "IBAN copied to clipboard"

**Membership Section:**

- Fee Due Date: 31/12/2025 (in colored chip)
- Fee Type: Annual
- Active Status: Yes (green) or No (red)
- "Renew Membership" button (blue, filled)

**Receipts Section:**

- A table showing all receipts for this member:
  - Number | Date | Amount | Reference | Status | Actions
  - CoolRunners/2025/001 | 01/01/2025 | €50.00 | Quota Anual | ✓ Generated | [Open] [Void]
- If no receipts: "No receipts yet"

**Actions Section:**

- "Send Birthday Message" button (with cake icon)

1. If I click the row again (or the "-" icon), the expanded view collapses smoothly

### Workflow 2.4: Renew Membership (Generate Receipt)

**As a user, when I want to renew a member's quota:**

1. I expand João Silva's row (see Workflow 2.3)
2. I see his current Fee Due Date: 15/11/2025 (orange chip - expiring soon)
3. I click the blue "Renew Membership" button
4. A dialog opens with title "Renew Membership - João Silva"
5. I see the form:
   - Current Due Date: 15/11/2025 (read-only, greyed)
   - Fee Type: Dropdown with options [Semestral, Annual] - defaulting to Annual
   - Amount: €50.00 (editable, prefilled from settings)
   - Reference: "Quota Anual 2025" (editable)
   - Start Date Toggle: Switch labeled "Use custom start date" (OFF by default)
   - Preview: "New due date will be: 15/11/2026" (calculated automatically)
6. I see the Fee Type is "Annual" and Amount is €50.00
7. The preview shows: "New due date will be: 15/11/2026" (current due date + 12 months)

**Scenario A: Standard renewal (from current due date):**
8. I keep all defaults and click "Confirm"
9. The button shows a spinner: "Generating receipt..."
10. After 2-3 seconds:
    - A green snackbar appears: "Membership renewed successfully"
    - The dialog closes
    - João's Fee Due Date updates to 15/11/2026 (green chip now)
    - A new receipt appears in his receipts list: CoolRunners/2025/123 | Today | €50.00 | Quota Anual 2025
    - The receipt is automatically uploaded to Google Drive

**Scenario B: Custom start date (due date expired, restarting from today):**

1. João's due date is 01/10/2025 (past, red chip)
2. I click "Renew Membership"
3. The dialog shows Start Date Toggle is ON by default (because expired)
4. Start Date shows today's date: 29/10/2025
5. Preview shows: "New due date will be: 29/10/2026" (start date + 12 months)
6. I can click the date picker to choose a different start date
7. If I change to 15/10/2025, preview updates: "New due date will be: 15/10/2026"
8. I click "Confirm"
9. Receipt is generated, membership renewed from the custom start date

**Scenario C: Change fee type:**

1. I change Fee Type to "Semestral"
2. Amount automatically updates to €30.00 (from settings)
3. Preview updates: "New due date will be: 15/05/2026" (+ 6 months)
4. I can still edit the amount if needed (e.g., change to €25.00 for a discount)
5. I click "Confirm" and renewal proceeds

**If I click "Cancel":**

- Dialog closes
- No receipt is generated
- Membership due date remains unchanged
- No money is charged

### Workflow 2.5: Void a Receipt (Undo Renewal)

**As a user, when I want to cancel/void a receipt:**

1. I expand João Silva's row
2. In the Receipts section, I see receipt CoolRunners/2025/123
3. Next to it, I see action buttons: [Open] [Open in Drive] [Void]
4. The [Void] button is red with a cancel icon
5. I click [Void]
6. A dialog opens with title "⚠️ Void Receipt"
7. I see:
   - Warning text: "Are you sure you want to void this receipt? This will:"
   - List: "Mark receipt as voided, Regenerate PDF with ANULADO watermark, Revert membership renewal"
   - Receipt details:
     - Number: CoolRunners/2025/123
     - Date: 29/10/2025
     - Amount: €50.00
     - Reference: Quota Anual 2025
   - Reason field: "Why are you voiding this receipt?" (required)
   - Buttons: [Cancel] [Confirm Void] (red)
8. I type in the reason: "Payment error - member requested refund"
9. I click "Confirm Void" (red button)
10. The button shows a spinner with text "Voiding receipt..."
11. Behind the scenes (what should happen):
    - System calls `ReceiptManager.StampAsVoidedAsync(receiptId, "ANULADO", reason)`
    - Receipt PDF is regenerated with big "ANULADO" watermark across it
    - New stamped PDF replaces the old one in the file system
    - Stamped PDF is uploaded to Google Drive (overwrites old version)
    - Receipt.IsVoided is marked true
    - Receipt.VoidedReason stores my text
    - João's membership due date reverts to the old date (before renewal)
    - Socio cache is rebuilt
12. After 3-4 seconds:
    - A green snackbar appears: "Receipt voided successfully. Membership restored to previous state."
    - The dialog closes
    - The receipt now shows a red "VOIDED" badge
    - The [Void] button is now disabled (greyed out)
    - João's Fee Due Date reverts to the original: 15/11/2025 (orange)
13. If I click [Open] on the voided receipt:
    - The PDF opens
    - I see a large "ANULADO" watermark across the entire document

**If I click "Cancel":**

- Dialog closes
- Receipt remains valid (not voided)
- Membership unchanged

### Workflow 2.6: View Receipt PDF

**As a user, when I want to see a receipt:**

1. I expand a member's row
2. In the Receipts section, I see receipt CoolRunners/2025/001
3. I click the [Open] button (eye icon)
4. My default PDF viewer opens (e.g., Adobe Reader, Edge)
5. I see a professional receipt document with:
   - Cool Runners logo and club info at top
   - "RECIBO" as title
   - Receipt number, date, member info
   - Line items with amounts
   - Total in bold
   - Signatures section at bottom
6. If the receipt is voided:
   - I see a large semi-transparent "ANULADO" watermark diagonally across every page

**If I click [Open in Drive]:**

- My browser opens a new tab
- Google Drive loads directly to that receipt file
- I can view, download, or share from Drive
- If the button is greyed out, nothing happens (Drive not uploaded yet)

### Workflow 2.8: Edit Member

**As a user, when I want to update member information:**

1. In the members list, I click the Edit button (pencil icon) on João's row
2. A dialog opens with title "Edit Member"
3. The form is identical to "Add Member" but all fields are pre-filled:
   - Full Name: João Silva
   - Birth Date: 15/03/1985
   - Email: `joao@example.com`
   - etc.
4. I change Email to `joao.silva@example.invalid`
5. I change Phone to "919876543"
6. I click "Save"
7. The button shows a spinner briefly
8. A green snackbar appears: "Member updated successfully"
9. The dialog closes
10. The table refreshes
11. João's row now shows the new email and phone

**If I change something to invalid (e.g., invalid email):**

- The field shows a red error
- The Save button is disabled
- I must fix it to proceed

### Workflow 2.9: Automatic Status Transitions

**As a club administrator, the system automatically manages member statuses based on quota payment status:**

> **When It Runs**: The automatic status transition system runs:
>
> - **Immediately on app startup** (checks all members as soon as the app opens)
> - **Every time the Socios page loads** (ensures list is always current)
> - **No manual intervention required** (fully automatic, runs in the background)

#### Automatic Demotion: Socio → Inactive (Immediate, No Grace Period)

1. When a Socio's Fee Due Date passes (even by 1 day), the system automatically demotes them to Inactive status.
2. This check runs immediately on app startup and every time the Socios page loads.
3. The member's Status changes from Socio → Inactive, and the suspension date is recorded.
4. All membership fields (DataAdesao, TipoQuota, DataVencimentoQuotas, ValorQuotas) are preserved for audit/history.
5. Inactive members remain visible on the Socios page for 30 days, allowing reactivation by renewal.
6. Reactivation (renewal) restores Status to Socio and generates a new receipt/transaction.

#### Automatic Archiving: Inactive → Cliente (After 30 Days)

1. If an Inactive member does not renew within 30 days of suspension, the system automatically archives them as Cliente.
2. This check runs on app startup and Socios page load.
3. Status changes from Inactive → Cliente, and quota fields (TipoQuota, DataVencimentoQuotas, ValorQuotas) are cleared.
4. DataAdesao and DataSuspensao are preserved for audit/history.
5. Archived members (Clientes) are no longer visible on the Socios page but remain in the system for transaction history.

**Status Transition Summary:**

| Status                | Condition                      | Automatic Action                                 | Grace Period         |
|-----------------------|-------------------------------|--------------------------------------------------|---------------------|
| Socio → Inactive      | Quota overdue by ANY amount   | Demote to Inactive immediately, preserve fields  | 0 days (immediate)  |
| Socio (Stay)          | Quota NOT overdue             | No action                                        | Must pay before due |
| Inactive → Cliente    | Inactive for > 30 days        | Archive as Cliente, clear quota fields           | 30 days inactivity  |
| Inactive (Stay)       | Inactive for ≤ 30 days        | No action                                        | Can reactivate      |

**Manual Status Changes (Administrator Actions):**

- Administrators can manually demote a Socio to Cliente at any time.
- Manual demotion to Cliente clears quota fields.
- All manual changes are recorded in StatusHistory with administrator details.

---

## 3. Clientes (Clients)

> **Note**: Clientes are stored in the unified `Person` table with `Status = Cliente`. The /clientes page filters to show only people with `Status = Cliente`. Clientes can be promoted to Socios, preserving all their transaction history.

### Workflow 3.1: View Clients List

**As a user, when I navigate to /clientes:**

1. I see page title "Clients Management" with subtitle "Manage client information"
2. I see a search bar
3. I see a count: "Showing 15 clients"
4. I see a table with columns: ID, Full Name, Birth Date, Phone, Actions
5. I see an "Add Client" button (blue, with person-add icon)
6. The table works exactly like Members (expand, sort, search)

**The workflow is nearly identical to Members, but simpler:**

### Workflow 3.2: Add New Client

1. Click "Add Client" button
2. Dialog opens with form (same fields as Members)
3. Fill in "Maria Costa" in Full Name
4. Fill in other fields
5. Click "Save"
6. Snackbar: "Client added successfully"
7. Dialog closes, table refreshes

### Workflow 3.3: View Client Details

1. Click on Maria's row to expand
2. See Personal Information section
3. See Financial Information (IBAN with copy button)
4. No Membership or Receipts sections
5. Click again to collapse

### Workflow 3.4: Promote Client to Socio (Member)

**As a user, when I want to convert a client into a paying member:**

1. I navigate to /clientes (Clients page)
2. I see João Santos in the clients table
3. I click the "Promote" button (switch account icon) next to João's name
4. A membership setup dialog opens: "Promote to Member: João Santos"
5. I see the EXACT SAME dialog as when renewing a Socio membership (Workflow 2.5):
   - Quota Type: Dropdown [Semestral, Annual, Bianual] - defaults to Semestral
   - Amount: €25.00 (pre-filled from settings based on quota type, editable)
   - Reference: "Quota Semestral 2025" (auto-generated, editable)
   - Start Date: Today's date (date picker)
   - Edit Start Date Toggle: OFF by default (uses today)
   - Preview: "Membership due date: 29/04/2026" (auto-calculated: today + 6 months)
6. I change Quota Type to "Annual"
7. The form instantly updates:
   - Amount: €50.00 (updated from settings)
   - Reference: "Quota Annual 2025" (updated)
   - Preview: "Membership due date: 29/10/2026" (updated: today + 12 months)
8. I confirm the defaults by clicking "Promote"
9. Behind the scenes:
   - João's Status changes from Cliente → Socio
   - TipoQuota set to Anual
   - DataAdesao (join date) set to today
   - DataVencimentoQuotas calculated as today + 12 months
   - ValorQuotas set to €50.00 (stored as 5000 cents)
   - A receipt PDF is generated automatically
   - A transaction record is created for balance tracking
10. A snackbar appears: "Receipt saved to [path]"
11. The "Open Receipt" dialog opens (Workflow 6.6)
12. I click "Open in Browser" to view the receipt PDF
13. The promotion dialog closes
14. João DISAPPEARS from the Clientes table (he's no longer a Client)
15. If I navigate to /socios, I see João now appears in the Members list with Status = Socio

**Key Points:**

- **Historical Preservation**: If João was previously a member and was archived, his old transaction history is preserved
- **Status Change**: João's Status field in the database changes from Cliente → Socio
- **No Data Loss**: All of João's personal information, past transactions, and equipment purchases are preserved

---

## 4. Eventos (Events)

### Workflow 4.1: View Events List

**As a user, when I navigate to /eventos:**

1. I see "Events" as page title
2. I see a search bar and "Add Event" button
3. I see table with columns: ID, Event Name, Event Type, Event Date, Participants, Balance, Actions
4. Each row shows:
   - Event name (bold)
   - Type (Race, Training, Quota, etc. user adds it)
   - Date (dd/MM/yyyy)
   - Participants chip: "25 Participants" (blue)
   - Balance chip: "€450.00" (green if positive, red if negative)
   - Edit/Delete buttons

### Workflow 4.2: Create New Event

**As a user, when I want to create an event:**

1. I click "Add Event" button (blue, with event icon)
2. Dialog opens with title "Add New Event"
3. I see form fields:
   - Event Name* (required)
   - Event Type* (dropdown: Race, Training, Quota Annual, Quota Semestral, Other)
   - Event Date* (date picker)
   - Member Price (euros)
   - Client Price (euros)
   - Location
   - Notes (textarea)
4. I type "Corrida de São Martinho" in Event Name
5. I select "Race" from Event Type
6. I pick date: 11/11/2025
7. I type "5.00" in Member Price (€5 for members)
8. I type "10.00" in Client Price (€10 for clients)
9. I type "Parque da Cidade" in Location
10. I click "Save"
11. Snackbar: "Event added successfully"
12. Dialog closes
13. Event appears in table with:
    - Participants: 0
    - Balance: €0.00 (grey)

### Workflow 4.3: Add Participants to Event

**As a user, when I want to register people for an event:**

1. I click on the event row to expand details
2. I see the Participants section with "Add Participants" button
3. I click "Add Participants" (blue button)
4. A dialog opens with title "Add Participants - Corrida de São Martinho"
5. I see two tabs at the top: [Members] [Clients]
6. The Members tab is active, showing:
   - A search box
   - A list of all members with checkboxes
   - Each member shows: Name, Fee Status, Price (€5.00)
   - Selected count at bottom: "0 selected"
7. I type "João" in search, list filters to show matching members
8. I check the box next to "João Silva"
9. The count updates: "1 selected"
10. I check the box next to "Maria Santos"
11. The count updates: "2 selected"
12. I click the "Clients" tab
13. I see the clients list with checkboxes
14. Each client shows: Name, Price (€10.00)
15. I check "António Costa"
16. The count updates: "3 selected (2 members, 1 client)"
17. I click the blue "Add Selected" button at the bottom
18. The button shows a spinner
19. Behind the scenes, for EACH participant:
    - **Transaction is created** (Type: EventIncome, Amount: price based on status)
    - EventoPerson record created linking person → event → transaction
    - Receipt MAY be generated (optional, depending on event type)
    - **Transaction is ALWAYS created even if no receipt**
20. A snackbar appears: "3 participants added successfully"
21. The dialog closes
22. The expanded event view refreshes:
    - Participants table now shows 3 rows:
      - João Silva | Member (blue chip) | €5.00 | [Remove]
      - Maria Santos | Member (blue chip) | €5.00 | [Remove]
      - António Costa | Client (grey chip) | €10.00 | [Remove]
    - Total participants chip: "3 Participants"
    - Balance chip: "€20.00" (green) - calculated as (2×€5 + 1×€10)
    - **Important**: All 3 transactions now appear in Balance page (even without receipts)

**If I click "Cancel":**


### Workflow 4.4: Remove Participant from Event

**As a user, when I want to unregister someone:**

1. In the expanded event view, Participants section
2. I see João Silva in the list
3. I click the [Remove] button (trash icon) next to his name
4. A confirmation dialog appears: "Remove João Silva from this event?"
5. I click "Confirm"
6. Snackbar: "Participant removed successfully"
7. Dialog closes
8. João's row disappears from participants list
9. Total participants updates: "2 Participants"
10. Balance updates: "€15.00" (recalculated without João's €5)

### Workflow 4.5: Add Financial Movement

**As a user, when I want to record an event expense or revenue:**

1. In the expanded event view, I see "Financial Movements" section
2. I click "Add Movement" button (blue)
3. A dialog opens with title "Add Financial Movement"
4. I see form:
   - Description* (text input)
   - Amount* (euros)
   - Type* (dropdown: Entry [Receita], Expense [Despesa])
   - Date (date picker, defaults to today)
5. I type "T-shirt printing" in Description
6. I type "150.00" in Amount
7. I select "Expense" from Type
8. I leave Date as today
9. I click "Save"
10. Behind the scenes:
    - EventoLancamento (financial movement) record created
    - **Transaction(s) created**:
      - If Receita > 0: Creates EventIncome Transaction
      - If Despesa > 0: Creates EventExpense Transaction
      - If BOTH > 0: Creates TWO separate Transactions
    - **Transactions ALWAYS created for lancamentos with amounts > 0**
11. Snackbar: "Financial movement added successfully"
12. Dialog closes
13. The movement appears in the movements table:
    - 29/10/2025 | Expenses | T-shirt printing | €150.00 | [Edit] [Delete]
14. The Balance chip updates: "€-130.00" (red now) - calculated as (€20 revenue - €150 expense)
15. The expense transaction now appears in Balance page

### Workflow 4.6: View Event Financial Balance

**As a user, I want to understand event profitability:**

In the expanded event view, I see the Financial Summary section with 4 KPI cards showing complete event finances:

**Financial Summary Cards:**

1. **Participant Income**: €20.00 (green)
   - Shows money collected from event registrations
   - Calculated from EventoPerson transactions
   - Includes both member and client registration fees

2. **Additional Income (Entries)**: €0.00 (green)
   - Shows other revenue sources (lancamento entries)
   - Calculated from EventoLancamento transactions with Type = Entry
   - Examples: sponsorships, donations, extra fees

3. **Total Expenses**: €150.00 (orange)
   - Shows all event costs
   - Calculated from EventoLancamento transactions with Type = Expense
   - Examples: venue rental, t-shirt printing, equipment purchases

4. **Net Balance**: €-130.00 (red with down arrow)
   - Shows overall event profitability
   - Calculated as: (Participant Income + Additional Income) - Total Expenses
   - Green if positive (profitable), red if negative (loss)

**How It Works:**

- The balance shown in the main events table matches the Net Balance in the expanded view
- Voided transactions are excluded from all calculations

**Example Breakdown:**

- Participants: €20.00
      - 2 Members × €5.00 = €10.00
      - 1 Client × €10.00 = €10.00
- Additional Entries: €0.00 (no lancamento income)
- Expenses: €150.00 (t-shirt printing)
- Net Balance: €-130.00 (€20.00 + €0.00 - €150.00)

**What This Tells Me:**

- The event is running at a €130 loss
- I need 26 more participants at €5 each to break even
- OR I need to reduce expenses
- OR I need to find sponsors (additional income)

### Workflow 4.6a: View Event Participant Statistics

**As a user, when I expand an event, I see participant statistics at the top:**

In the Event Information section, I see a "Participants" field showing:

This gives me an instant overview without opening "Gerir Participantes".

**Example:**

- 3 are members (paying €5 each)
- 2 are clients (paying €10 each)
- I see: [5 Total] [3 Sócios] [2 Clientes]


**Notes:**

- Voided participants are excluded from counts
- Chips only show if count > 0 (no "0 Clients" chip shown)
- Click "Gerir Participantes" button to see full list with names

### Workflow 4.6b: View All Event Transactions (Unified List)

**As a user, I want to see ALL financial movements for an event in one place:**

In the expanded event view, the "Movements" section shows a unified table with:

- **Participant registrations** - income from people joining the event
- **Lancamento income** - additional revenue (sponsorships, donations)
- **Lancamento expenses** - event costs (venue, equipment, supplies)

**Table Columns:**

1. **Date**: When the transaction occurred (dd/MM/yyyy)
2. **Type**: Chip showing transaction category
   - Blue "Participant" chip with person icon - participant registration
   - Green "Entry" chip with money icon - additional income
   - Red "Expense" chip with receipt icon - event expense
3. **Description**: What happened
   - Participants: "João Silva - Sócio" or "Maria Costa - Cliente"
   - Income: "Sponsorship - Receita"
   - Expense: "T-shirt printing - Despesa"
4. **Notes**: Additional details (if any)
5. **Revenue**: Green chip showing income amount (€)
6. **Expense**: Red chip showing expense amount (€)

**Example View:**

| Date | Type | Description | Notes | Revenue | Expense |
|------|------|-------------|-------|---------|---------|
| 02/11/2025 | Participant | João Silva - Sócio | - | €5.00 | - |
| 02/11/2025 | Participant | Maria Costa - Cliente | - | €10.00 | - |
| 01/11/2025 | Entry | Sponsorship - Receita | Local business | €100.00 | - |
| 31/10/2025 | Expense | T-shirt printing - Despesa | 50 shirts @ €3 | - | €150.00 |

**Voided Transactions:**

- Voided transactions still appear in the list (for audit trail)
- They show a red "VOIDED" badge next to the description
- They are excluded from financial summary calculations

**Sorting:**

- Transactions are sorted by date (most recent first)
- This shows the chronological order of financial activity

**What This Tells Me:**

- I can see exactly who paid and how much
- I can track all income sources (participants + other revenue)
- I can see all event costs in one place
- I have a complete financial audit trail

### Workflow 4.6c: Event Finance Updates

**As a user, I see event finances update automatically when I:**

1. **Add a Participant:**
   - Participant Income increases by registration fee
   - Net Balance increases
   - Transaction created (Type: EventIncome)
   - Participant appears in Movements table

2. **Remove a Participant:**
   - Participant Income decreases
   - Net Balance decreases
   - Transaction voided
   - Transaction marked as VOIDED in Movements table

3. **Add Financial Movement (Income):**
   - Additional Income increases by entry amount
   - Net Balance increases
   - Transaction created (Type: EventIncome)
   - Entry appears in Movements table

4. **Add Financial Movement (Expense):**
   - Total Expenses increases by expense amount
   - Net Balance decreases
   - Transaction created (Type: EventExpense)
   - Expense appears in Movements table

5. **Add Financial Movement (Both Income & Expense):**
   - Both Additional Income and Total Expenses increase
   - TWO transactions created (one EventIncome, one EventExpense)
   - TWO rows appear in Movements table
   - Net Balance shows net effect

6. **Delete Financial Movement:**
   - Associated transactions deleted
   - All financial cards update immediately
   - Transactions removed from Movements table
   - Net Balance recalculates

7. **Void a Participant or Movement:**
   - Transaction marked as voided (IsVoided = true)
   - Voided transactions excluded from all financial calculations
   - Financial cards update to reflect voiding
   - Transaction remains in Movements table with VOIDED badge

**Key Features:**

- **Real-time Updates**: All 4 financial cards + Movements table refresh immediately after any operation
- **Automatic Calculation**: No manual recalculation needed - system handles it
- **Transaction-Based**: Single source of truth ensures balance page matches event finances
- **Separation of Income Sources**: Clearly distinguishes participant fees from other revenue
- **Complete Visibility**: ALL transactions visible in one unified list
- **Audit Trail**: All transactions preserved (even voided) for historical tracking

### Workflow 4.7: Void Event Receipt (Quota Events)

**For quota-type events that generate receipts:**

1. I expand a "Quota Annual" event
2. In the Receipts section, I see receipts generated for participants
3. I click [Void] next to a receipt
4. Dialog opens: "Void Receipt"
5. I enter reason: "Participant cancelled"
6. I click "Confirm Void"
7. Button shows spinner: "Voiding receipt..."
8. Behind the scenes:
   - `ReceiptManager.StampAsVoidedAsync()` is called
   - PDF is regenerated with "ANULADO" watermark
   - File is updated and uploaded to Drive
   - Receipt is marked voided
9. Snackbar: "Receipt voided successfully"
10. Receipt shows "VOIDED" badge

**This should work identically to Socios receipt voiding.**

---

## 5. Equipamento (Equipment)

### Workflow 5.1: View Equipment List

**As a user, when I navigate to /equipamento:**

1. I see "Equipment" as page title with subtitle "Manage equipment and sales"
2. I see search bar and "Add Equipment" button
3. I see table with columns: ID, Name, Stock, Actions
4. Each row shows:
   - Equipment item name (e.g., "Cool Runners T-Shirt")
   - Stock count: "23" (calculated: entries - sales)
   - Edit/Delete buttons

### Workflow 5.2: Add Equipment Item

**As a user, when I want to add a new product:**

1. I click "Add Equipment" button
2. Dialog opens: "Add Equipment"
3. I see form:
   - Name* (required)
   - Description
   - SKU
   - Unit Price (euros)
4. I type "Cool Runners Cap" in Name
5. I type "cap-black-2025" in SKU
6. I type "12.50" in Unit Price
7. I click "Save"
8. Snackbar: "Equipment added successfully"
9. Dialog closes
10. Cap appears in table with Stock: 0 (no entries yet)

### Workflow 5.3: View Equipment Details

**As a user, when I want to see stock and sales:**

1. I click on "Cool Runners Cap" row to expand
2. I see a detailed card with sections:

**Summary Section (4 tiles in a row):**

- Total Stock: 0 (sum of all stock entries)
- Total Sold: 0 (sum of all sales)
- Stock Left: 0 (stock - sold)
- Revenue: €0.00 (sales × prices)

**Stock Entries Section:**

- "Add Stock" button (blue)
- Table: Date | Quantity | Unit Cost | Actions
- Currently empty: "No stock entries"

**Sales Section:**

- "Record Sale" button (blue)
- Table: Date | Qty | Amount | Buyer | Event | Receipt | Status | Actions
- Currently empty: "No sales recorded"

### Workflow 5.4: Add Stock Entry

**As a user, when I receive inventory:**

1. In expanded equipment view, Stock Entries section
2. I click "Add Stock" button
3. Dialog opens: "Add Stock Entry"
4. I see form:
   - Quantity* (integer)
   - Unit Cost* (euros - what I paid per unit)
   - Date (defaults to today)
5. I type "50" in Quantity (bought 50 caps)
6. I type "6.00" in Unit Cost (paid €6 per cap)
7. I click "Save"
8. Button shows spinner
9. Behind the scenes:
   - EquipmentStockEntry record created
   - **Transaction created** stock purchases will create EquipmentExpense transactions
   - Stock quantity is updated immediately
10. Snackbar: "Stock entry added successfully"
11. Dialog closes
12. Stock entry appears in table:
    - 29/10/2025 | 50 | €6.00 | [Edit] [Delete]
13. Summary tiles update:
    - Total Stock: 50
    - Stock Left: 50 (50 - 0 sold)

### Workflow 5.5: Record a Sale

**As a user, when I sell equipment:**

1. In expanded equipment view, Sales section
2. I click "Record Sale" button
3. Dialog opens: "Record Sale - Cool Runners Cap"
4. I see form:
   - Quantity* (integer) - with warning "Available stock: 50"
   - Unit Price* (euros) - prefilled to €12.50 (from item settings)
   - Buyer* (dropdown with search)
   - Event (optional dropdown)
   - Date (defaults to today)
5. I type "2" in Quantity
6. Unit Price shows €12.50 (I can change if giving discount)
7. I click the Buyer dropdown
8. I see searchable list with two sections: Members, Clients
9. I type "João" and select "João Silva" (Member)
10. I leave Event empty (not event-related)
11. I click "Save"
12. Button shows spinner: "Recording sale..."
13. Behind the scenes (IN THIS ORDER):
    - EquipmentSale record created
    - **Transaction ALWAYS created** (Type: EquipmentSale, Amount: €25.00)
    - Receipt MAY be generated (optional, based on buyer type or manual selection)
    - If receipt generated:
      - Receipt PDF created with: Item name, Quantity 2, Unit price €12.50, Total €25.00
      - Receipt saved to disk
      - Receipt uploaded to Google Drive
      - Receipt.ID linked to Transaction
    - **IMPORTANT**: Transaction exists even if NO receipt is generated
    - Stock decremented (Total Sold +2, Stock Left -2)
14. After 3-4 seconds:
    - Snackbar: "Sale recorded successfully. Receipt generated." (or "Sale recorded successfully" if no receipt)
    - Dialog closes
15. Sale appears in table:
    - 29/10/2025 | 2 | €25.00 | João Silva | - | [Receipt Chip] | [Edit] [Void]
    - Receipt Chip shows blue with cloud icon (uploaded)
16. Summary tiles update:
    - Total Sold: 2
    - Stock Left: 48 (50 - 2)
    - Revenue: €25.00

**If I try to sell 100 but only have 50:**

- Error appears: "Insufficient stock. Available: 50"
- Save button disabled
- I must reduce quantity

### Workflow 5.6: Void a Sale ⚠️ **CRITICAL - CURRENTLY BROKEN**

**As a user, when I need to cancel a sale (refund):**

1. In the Sales table, I see the sale to João Silva (2 caps, €25.00)
2. I click the [Void] button (red, cancel icon)
3. Dialog opens: "⚠️ Void Sale"
4. I see:
   - Warning: "This will void the sale, restore stock, and stamp the receipt as ANULADO"
   - Sale details:
     - Date: 29/10/2025
     - Quantity: 2
     - Amount: €25.00
     - Buyer: João Silva
     - Receipt: CoolRunners/2025/456
   - Reason field: "Why are you voiding this sale?" (required)
5. I type: "Customer returned items - wrong size"
6. I click "Confirm Void" (red button)
7. Button shows spinner: "Voiding sale..."

**WHAT SHOULD HAPPEN (but currently doesn't fully):**

1. Behind the scenes (CORRECT SEQUENCE):
   - **STEP 1**: Call `ReceiptManager.StampAsVoidedAsync(receiptId, "ANULADO", reason)`
     - Regenerate receipt PDF with "ANULADO" watermark
     - Update receipt.FilePath to stamped version
     - Compute MD5 hash
     - Upload stamped PDF to Google Drive
     - Update receipt.DriveFileId
     - Mark receipt.IsVoided = true
     - Store receipt.VoidedReason
   - **STEP 2**: Mark sale.IsVoided = true
   - **STEP 3**: Store sale.VoidedReason and VoidedAt timestamp
   - **STEP 4**: Void related transaction (call TransactionService.VoidTransactionAsync)
   - **STEP 5**: Restore stock (add 2 back to stock left)

2. After 3-4 seconds:
   - Snackbar: "Sale voided successfully. Receipt stamped as ANULADO and stock restored."
   - Dialog closes

3. The sale row updates:
    - Shows red "VOIDED" badge
    - Receipt chip shows "VOIDED" in red
    - [Void] button is now disabled (greyed)
    - Amount shows with strikethrough: €25.00

4. Summary tiles update:
    - Total Sold: 0 (voided sales excluded)
    - Stock Left: 50 (2 returned)
    - Revenue: €0.00 (voided sales excluded)

5. If I click the Receipt chip to open the PDF:
    - PDF opens with large "ANULADO" watermark across it

**WHAT CURRENTLY HAPPENS (BUG 🐛):**

- Step 1 is MISSING - Receipt is NOT regenerated with watermark
- Only steps 2-5 happen
- Receipt PDF remains unchanged (no watermark)
- Database shows voided but file is not stamped
- Inconsistent with Socios and Receipts voiding behavior

### Workflow 5.7: View Sale Receipt

1. I click the Receipt chip (blue with cloud icon)
2. My PDF viewer opens
3. I see the receipt showing:
   - Cool Runners header
   - Receipt number
   - João Silva's info
   - Line item: "Cool Runners Cap × 2 @ €12.50 = €25.00"
   - Total: €25.00
4. If voided (and working correctly), I should see "ANULADO" watermark

---

## 6. Recibos (Receipts)

### Workflow 6.1: View Receipts List

**As a user, when I navigate to /recibos:**

1. I see "Receipts" as page title
2. I see filters at top:
   - Search box (placeholder: "Search receipts...")
   - Date range picker
   - "CSV" and "PDF" export buttons (right side)
3. I see table with columns: Number, Date, Full Name, Amount, Reference, Actions
4. Each row shows:
   - Receipt number: CoolRunners/2025/123
   - Date: 29/10/2025
   - Member name: João Silva
   - Amount: €50.00
   - Reference: Quota Anual 2025
   - Actions: [Open] [Open in Drive] [Edit] [Void]
5. Voided receipts show red "VOIDED" chip next to number
6. Table has pagination (15 per page)

### Workflow 6.2: Search and Filter Receipts

**As a user, when I want to find specific receipts:**

1. I type "João" in search box
2. Table instantly filters to show only receipts for João Silva
3. I click the date range picker
4. I select "From: 01/10/2025 To: 31/10/2025"
5. Table filters to show only October receipts for João
6. Count updates to show filtered count

### Workflow 6.3: Edit Receipt (Regenerate)

**As a user, when I need to correct a receipt:**

1. I see receipt CoolRunners/2025/123 for João (€50.00, Quota Anual)
2. I click the [Edit] button (pencil icon)
3. Dialog opens: "Edit Renewal - CoolRunners/2025/123"
4. I see form:
   - Amount: €50.00 (editable)
   - Reference: "Quota Anual 2025" (editable)
   - Quota Type: Annual (dropdown)
   - Start Date Toggle: OFF
   - Preview: "New due date will be: 29/10/2026"
5. I change Amount to €45.00 (gave discount)
6. I change Reference to "Quota Anual 2025 - Desconto Sócio"
7. Preview updates based on quota type
8. I click "Regenerate"
9. Button shows spinner: "Regenerating receipt..."
10. Behind the scenes:
    - Receipt PDF regenerated with new values
    - Receipt record updated (AmountCents, Reference)
    - Related socio due date updated (if quota type changed)
    - PDF re-uploaded to Drive
11. Snackbar: "Receipt updated successfully"
12. Dialog closes
13. Table refreshes showing new amount and reference

**[Edit] button is disabled if receipt is voided.**

### Workflow 6.4: Void Receipt

**As a user, when I want to cancel a receipt:**

1. I see receipt CoolRunners/2025/123
2. I click the [Void] button (red, cancel icon)
3. Dialog opens: "⚠️ Void Receipt"
4. I see:
   - Warning message
   - Receipt details:
     - Number: CoolRunners/2025/123
     - Date: 29/10/2025
     - Amount: €50.00
     - Reference: Quota Anual 2025
   - Reason field (required)
5. I type reason: "Payment error - duplicate charge"
6. I click "Confirm Void"
7. Button shows spinner: "Voiding receipt..."
8. Behind the scenes (CORRECT IMPLEMENTATION):
   - Call `ReceiptManager.StampAsVoidedAsync(receiptId, "ANULADO", reason)`
   - PDF regenerated with "ANULADO" watermark
   - receipt.FilePath updated to stamped version
   - MD5 hash computed
   - Stamped PDF uploaded to Drive
   - receipt.DriveFileId updated
   - receipt.IsVoided = true
   - receipt.VoidedReason stored
   - Audit entry added
9. Snackbar: "Receipt voided successfully. Stamped version uploaded."
10. Dialog closes
11. Receipt row updates:
    - Red "VOIDED" chip appears
    - [Void] button disabled
    - [Edit] button disabled
12. If I open the receipt, I see "ANULADO" watermark

### Workflow 6.5: Export Receipts

**As a user, when I want to export data:**

**CSV Export:**
 
1. I click "CSV" button
2. A file downloads: "receipts_2025-10-29.csv"
3. I open it in Excel
4. I see columns: Number, Date, Name, Amount, Reference, Status
5. Voided receipts show "VOIDED" in Status column

**PDF Export:**
 
1. I click "PDF" button
2. A file downloads: "receipts_report_2025-10-29.pdf"
3. I open it
4. I see a formatted report with:
   - Title: "Receipts Report - October 2025"
   - Summary: Total Count, Total Amount, Date Range
   - Table with all receipts
   - Page numbers
   - Cool Runners branding

---

## 7. Balanço (Balance)

### Workflow 7.1: View Financial Balance

**As a user, when I navigate to /balanco:**

1. I see "Financial Balance" as title with subtitle "Financial activity overview"
2. At top, I see:
   - Year selector: numeric field showing "2025"
   - "Load" button (blue)
   - "Export CSV" button (grey, disabled)
3. Below, I see 4 KPI cards (initially empty):
   - Total Income: €0.00
   - Total Expenses: €0.00
   - Average Transaction: €0.00
   - Net Balance: €0.00 (with info icon and "Unaffected by filters" label)

### Workflow 7.2: Load Balance for Year

**As a user, when I want to see this year's finances:**

1. Year selector shows "2025" (current year by default)
2. I click "Load" button
3. Button shows spinner briefly
4. After 1-2 seconds:
   - KPI cards populate:
     - Total Income: €3,450.00 (green)
     - Total Expenses: €1,890.00 (orange)
     - Average Transaction: €42.50 (blue)
     - Net Balance: €1,560.00 (dark, bold) with info icon
   - Export CSV button becomes enabled (blue)
5. Below the cards, I see transaction count: "Showing 145 of 145 transactions"
6. I see "Detailed Movements for 2025" section
7. I see filter chips: [All] [Quotas] [Events] [Equipment] [Manual Transactions] [Other]
8. "All" chip is selected (primary color)
9. I see a table with columns: Date, Category, Description, Amount, Actions
10. The table shows all transactions with pager showing "1-30 of 145" format
11. Table is paginated (30 per page)
12. I can sort by clicking column headers
13. I can expand rows to see transaction details

### Workflow 7.3: Filter by Category (Multi-Select)

**As a user, when I want to filter transactions by category:**

1. I click the [Quotas] filter chip
2. The chip becomes highlighted (primary color)
3. [All] chip returns to default color
4. The table instantly filters to show only quota-related transactions
5. The KPI cards recalculate for filtered view:
   - Total Income: €2,500.00 (just quota payments)
   - Total Expenses: €0.00 (quotas don't have expenses)
   - Average Transaction: €50.00
   - Net Balance: €1,560.00 (UNCHANGED - always shows total)
6. Count shows: "Showing 50 of 145 transactions"
7. Pager updates: "1-30 of 50"

**When I click [Equipment] while [Quotas] is active:**

1. [Equipment] chip becomes highlighted
2. [Quotas] chip becomes unhighlighted
3. Table now shows only equipment transactions (filter replaced, not combined)
4. KPI cards recalculate for equipment only:
   - Total Income: €450.00 (equipment sales)
   - Total Expenses: €600.00 (stock purchases)
   - Average Transaction: €75.00
   - Net Balance: €1,560.00 (UNCHANGED - always shows total)
5. Count shows: "Showing 14 of 145 transactions"

**When I click [All]:**

- All category filters clear
- [All] chip becomes highlighted
- Full data returns
- Filtered KPIs show totals for all categories

**Important**: Only ONE category filter can be active at a time. Clicking a category chip toggles it. The Net Balance card ALWAYS shows the total balance regardless of filters - it has an info icon with tooltip "Unaffected by filters".

### Workflow 7.4: Understand Statistics and Initial Balance Exclusion

**As a user, I notice statistics behave differently:**

**When viewing all transactions:**

1. Total Income: €3,500.00 (includes all income)
2. Total Expenses: €1,890.00 (includes all expenses)
3. Average Transaction: €42.50 (calculated from 80 regular transactions)
4. Net Balance: €1,610.00 (always shows total)
5. Count: "Showing 81 of 81 transactions"

**I expand the first transaction (row 1) and see:**

- Date: 01/01/2025
- Category: Manual Transactions
- Description: Initial Balance
- Amount: €50.00 (entry, green)
- Transaction Type: chip with AccountBalance icon, "Initial Balance" label, info color
- Tooltip: "Initial balance excluded from statistics (average, counts)"

**I notice:**

- Although I see 81 transactions in the table
- Average Transaction excludes the Initial Balance (calculated from 80 transactions)
- Transaction counts in statistics exclude Initial Balance
- This is because Initial Balance is setup data, not operational activity

**When I filter by [Manual Transactions]:**

1. I see all 5 manual transaction types:
   - Initial Balance (blue chip with AccountBalance icon)
   - Cash Deposit (green chip with AttachMoney icon)
   - Cash Withdrawal (orange chip with Money icon)
   - Bank Transfer (purple chip with SwapHoriz icon)
   - Correction (red chip with Edit icon)
2. Statistics exclude Initial Balance but include other manual transactions
3. Net Balance still shows €1,610.00 (unchanged)

### Workflow 7.5: View Transaction Details

**As a user, when I want to see transaction details:**

1. I click the expand icon (chevron) on any transaction row
2. Row expands to show:
   - Full Description (if long)
   - Transaction Type: chip with icon and localized name
   - Attachments: if any (receipts, invoices)
   - Notes: if any
3. For manual transactions, I see the specific type:
   - "Initial Balance" (blue, AccountBalance icon)
   - "Cash Deposit" (green, AttachMoney icon)
   - "Cash Withdrawal" (orange, Money icon)
   - "Bank Transfer" (purple, SwapHoriz icon)
   - "Correction" (red, Edit icon)
4. For automatic transactions (from quotas, events, equipment), type is shown but less prominent
5. I click expand icon again to collapse row

### Workflow 7.6: Add Manual Transaction

**As a user, when I need to record a cash deposit:**

1. I click "Add Transaction" button (blue, top right)
2. Dialog opens: "Add Manual Transaction"
3. I see fields:
   - Transaction Type dropdown: [Select Type]
   - Amount: €0.00
   - Description: ""
   - Date: 2025-01-15 (today)
4. I select "Cash Deposit" from dropdown
5. I enter Amount: €150.00
6. I enter Description: "Cash from event merchandise sales"
7. I click "Save"
8. Dialog closes
9. Snackbar: "Manual transaction added successfully"
10. Table refreshes, new transaction appears
11. KPI cards update:
    - Total Income increases by €150.00
    - Net Balance increases by €150.00
    - Average Transaction recalculates
12. I expand the new row and see:
    - Transaction Type: "Cash Deposit" (green chip, AttachMoney icon)

### Workflow 7.7: View Previous Year

**As a user, when I want to see 2024 finances:**

1. I change Year selector from 2025 to 2024
2. I click "Load"
3. Button shows spinner
4. Data loads for 2024:
   - KPIs show 2024 totals
   - Table shows 2024 movements
   - Filters apply to 2024 data
   - Net Balance shows 2024 total (unchanged by filters)

### Workflow 7.8: Export CSV

**As a user, when I want the data in Excel:**

1. With 2025 loaded, I click "Export CSV"
2. File downloads: "balance_2025.csv"
3. I open in Excel
4. I see columns: Date, Category, Description, Amount, Type
5. All movements are included (or just filtered ones if filter active)
6. I can now create my own charts/analysis

### Workflow 7.9: Understand Financial Health

**As a user, I interpret the balance page:**

**Positive Net Balance (Green):**

- Net Balance: €1,560.00 (green)
- Interpretation: Club is profitable, has reserves

**Negative Net Balance (Red):**

- Net Balance: €-340.00 (red)
- Interpretation: Club is spending more than earning, needs more revenue

**Category Analysis:**

- Quotas: High income (good - stable revenue)
- Events: Varies (check if profitable per event)
- Equipment: Shows stock investment vs sales
- Manual Transactions: Track cash flow and corrections

**Key Insights:**

- Net Balance ALWAYS shows total (unaffected by category filters)
- Average Transaction excludes Initial Balance (setup data)
- Transaction counts exclude Initial Balance
- Each manual transaction type has a distinct icon and color
- Pager shows actual values like "1-30 of 145" not placeholders

This helps me make decisions like:

- Raise quota prices?
- Increase event fees?
- Reduce equipment stock?
- Find more sponsors?
- Adjust cash reserves?

---

## 8. Definições (Settings)

### Workflow 8.1: Change Language

**As a user, when I want the app in English:**

1. I navigate to /definicoes (Settings)
2. I see "Settings" as title
3. First section: "Language"
4. I see a dropdown currently showing "Português"
5. I click the dropdown
6. I see options: Português, English
7. I select "English"
8. Immediately:
   - All UI text changes to English
   - "Settings" stays, but "Definições" is gone
   - All buttons, labels, messages now in English
9. No save button needed - change is instant and persisted
10. If I close and reopen app, language remains English

### Workflow 8.2: Edit Club Profile

**As a user, when I want to update club information:**

1. In Settings, I see "Club Profile" section
2. I see form with fields:
   - Club Name: "Cool Runners"
   - Tagline: "Run, Have Fun, Repeat"
   - Tax Number (NIF): "123456789"
   - Default Place: "Parque da Cidade"
   - Address Line 1: "Rua Example, 123"
   - Address Line 2: "Edifício A"
   - City/Postal: "Porto, 4000-000"
3. I change Tagline to "Running Together Since 2020"
4. I change Tax Number to "987654321"
5. I click the blue "Save" button below the form
6. Button shows spinner briefly
7. Snackbar: "Club profile saved successfully"
8. Changes are persisted
9. New receipts will now show:
   - Updated tagline
   - New tax number

### Workflow 8.3: Configure Receipt Numbering

**As a user, when I want to control receipt numbers:**

1. I scroll to "Receipt Numbering" section
2. I see info alert: "Receipts are numbered as: CoolRunners/2025/1, CoolRunners/2025/2, etc. Current next number: 124"
3. I see field "Next Receipt Number: 124"
4. I want to skip some numbers (organizational reasons)
5. I change it to "200"
6. I click "Save"
7. Snackbar: "Receipt numbering updated"
8. Next receipt generated will be CoolRunners/2025/200

**Reset Receipt Numbering:**

1. I click "Reset Receipt Numbering" button (orange, outlined)
2. Dialog appears: "⚠️ Reset Receipt Numbering"
3. Warning: "This will reset the counter to 1 for the new year. Only do this on January 1st!"
4. I click "Confirm Reset"
5. Snackbar: "Receipt numbering reset to 1"
6. Next receipt will be CoolRunners/2025/1

### Workflow 8.4: Set Default Quota Prices

**As a user, when I want to change membership fees:**

1. I scroll to "Default Quota Pricing" section
2. I see info alert: "These are the default amounts used when renewing membership"
3. I see fields:
   - Semestral: €30.00
   - Annual: €50.00
4. I change Annual to €55.00 (5 euro increase)
5. I click "Save"
6. Snackbar: "Default quota pricing updated"
7. From now on:
   - When I renew someone with "Annual" type
   - The dialog pre-fills €55.00 (I can still edit per-person)

**Note**: This doesn't change existing renewals, only future ones.

### Workflow 8.5: Connect Google Drive

**As a user, when I want to enable cloud backup:**

1. I scroll to "Google Drive Backup" section
2. I see status: "Disconnected" (red chip)
3. I see "Connect Google Drive" button (blue)
4. I click "Connect Google Drive"
5. A browser window opens showing Google OAuth screen
6. I see: "CRMLight wants to access your Google Drive"
7. I see permissions requested:
   - "See, edit, create, and delete files in Google Drive"
8. I click "Allow"
9. Browser redirects back to app
10. Status updates to: "Connected" (green chip)
11. I see account email: "`myemail@example.invalid`"
12. I see "Last sync: Just now"
13. I see new buttons:
    - "Sync Now" (blue)
    - "Disconnect" (red, outlined)
14. Automatic syncing begins:
    - Database backs up every 5 minutes
    - Receipts upload immediately when generated

### Workflow 8.6: Manual Sync

**As a user, when I want to force a backup:**

1. With Drive connected, I click "Sync Now"
2. Button shows spinner: "Syncing..."
3. After 3-5 seconds:
   - Snackbar: "Backup completed successfully"
   - "Last sync" timestamp updates to "Just now"
4. My database is now safely backed up to Drive

**If sync fails (no internet):**
- Snackbar: "Sync failed: No internet connection"
- Button returns to normal
- I can retry when online

### Workflow 8.7: Export Logs (Debugging)

**As a user, when I have a problem and need to share logs:**

1. I scroll to "Logs" section
2. I click "Export Logs" button
3. A save dialog opens
4. I choose location: Downloads folder
5. File saves as: "crmlight_logs_2025-10-29.zip"
6. Snackbar: "Logs exported successfully"
7. I can now email this ZIP to support

---

## Appendix: Voiding Pattern Consistency

### ⚠️ CRITICAL: All Voiding Operations Must Follow This Exact User Experience

**Across Socios, Receipts, Equipment, and Events, when I void a receipt:**

1. **I see a Void button** (red, cancel icon)
   - Only enabled for non-voided receipts
2. **I click Void**
3. **Dialog opens with warning**
   - Shows receipt details
   - Requires reason text field
   - Has [Cancel] and [Confirm Void] buttons
4. **I type a reason**: "Customer requested refund"
5. **I click Confirm Void**
6. **Button shows loading**: "Voiding receipt..."
7. **I wait 3-4 seconds** (behind scenes: PDF watermarking, Drive upload)
8. **Success message appears**: "Receipt voided successfully. Stamped version uploaded."
9. **I see the result**:
   - Receipt has red "VOIDED" badge
   - Void button is now disabled
   - If I open PDF, I see "ANULADO" watermark
10. **Related changes happen**:
    - Stock restored (equipment)
    - Membership reverted (socios)
    - Transaction voided (all)

**This experience MUST be identical in:**
- ✅ Socios.razor (membership renewals) - WORKING
- ✅ Receipts.razor (direct receipt voiding) - WORKING
- ❌ Equipamento.razor (equipment sales) - BROKEN (no watermark)
- ⚠️ Eventos.razor (event receipts) - VERIFY

**If the experience differs, it's a bug.**

---

## Document Status

This document describes **how the application SHOULD work** from the user's perspective.

**Known Issues:**
- Equipment sale voiding doesn't watermark receipts (Workflow 5.6)
- Any other inconsistencies between pages

**For developers:**
These workflows serve as acceptance criteria. Tests should verify each step happens as described.

---

## End of User Workflows
