# Sprint tickets — Plant Maintenance

**Timebox: 2–3 hours.** Work top to bottom; they get harder as you go. Commit after each ticket. If one eats more than 25 minutes, write down what you know, skip it, and come back.

Each ticket is written by whoever reported it. They describe what they saw, not why.

---

## PM-101 · API won't start after pulling the latest code
**Reported by:** Dana (developer)

I pulled `main`, opened the solution in Visual Studio and pressed F5 on the API. The console window opens, prints an exception, and the process exits before it says "Now listening on". Nothing else in the app works because the API never comes up.

**Steps to reproduce**
1. Open `PlantMaintenance.sln`.
2. Run the `PlantMaintenance.Api` project (profile `http`).

**Expected:** The API starts and listens on http://localhost:5080.
**Actual:** It crashes on startup.

---

## PM-102 · Web app shows "Failed to fetch" and no data
**Reported by:** Rosa (shift supervisor)

The web page opens, but there's a red "Failed to fetch" banner, the dashboard says "Loading dashboard…" forever, and the work order list is empty. Our developer says the API is running: if I paste http://localhost:5080/api/equipment into the browser, I get a page of data.

**Steps to reproduce**
1. Start the API.
2. Start the client (`npm run dev` in `client/`) and open http://localhost:5173.

**Expected:** Dashboard numbers and the work order list load.
**Actual:** "Failed to fetch", nothing loads.

---

## PM-103 · Unit test failing on main, and a job got started with nobody assigned
**Reported by:** build pipeline + Luis (night shift lead)

The pipeline is red. `dotnet test` (or Test Explorer → Run All) shows two failures:

```
Failed WorkOrderRulesTests.Starting_work_requires_an_assigned_technician(from: Open)
Failed WorkOrderRulesTests.Starting_work_requires_an_assigned_technician(from: OnHold)
```

Separately, Luis says that last night a work order went to "In progress" while it still showed "Unassigned", and nobody knew who was working on it. We're supposed to block that.

**Steps to reproduce**
1. Run all tests.
2. In the app, create a work order, don't assign anyone, open it and click **Start work**.

**Expected:** Tests pass. Starting an unassigned work order is refused with a message.
**Actual:** Two test failures. The work order starts.

---

## PM-104 · Clicking a work order shows "Couldn't load this work order"
**Reported by:** Rosa (shift supervisor)

Whenever I click a row in the work order list, the side panel says "Couldn't load this work order: 500 Internal Server Error". It happens for every work order, old and new. Same thing right after I create a new one.

**Steps to reproduce**
1. Open the **Work orders** tab.
2. Click any row.

**Expected:** The panel shows the work order's details, technician and actions.
**Actual:** Error in the panel. The API console shows an exception for each click.

---

## PM-105 · Newest work orders are missing, and some filters show nothing
**Reported by:** Marcus (maintenance planner)

1. I created a work order and went back to the list. It wasn't at the top, even though the list is supposed to be newest first. I paged around and couldn't find it on page 1.
2. When I filter **Status = Open** and **Priority = Critical**, the pager underneath says "Page 1 of 1 · 3 work orders", but the table says "No work orders match these filters."
3. Clicking **Next** all the way to the last page gives an empty table.

**Expected:** Page 1 starts with the newest work order; the rows shown match the count; every page, including the last, has rows.
**Actual:** As above.

---

## PM-106 · Repair time report numbers are too low
**Reported by:** Priya (maintenance manager)

The **Reports → Repair time by equipment** page says our plant average is about 11 hours, and no machine is above 14 hours. That can't be right. Low-priority jobs regularly take most of a week. Pick any completed Low-priority work order: the Reported and Completed dates are often days apart.

It's wrong for 30, 90 and 365 days alike.

**Steps to reproduce**
1. Open **Reports**.
2. Compare the averages with a few completed work orders' Reported and Completed times.

**Expected:** Averages reflect the real time from report to completion (the plant average should be roughly two days).
**Actual:** Every number is between about 9 and 14 hours.

---

## PM-107 · Feature: validate new work orders properly
**Requested by:** Marcus (maintenance planner)

People are creating work orders with titles like "fix" or "broken", and with due dates in the past (usually a typo in the year). Please tighten up the **New work order** form:

- Title must be at least **5 characters** (max stays 200).
- Due date is optional, but if given it can't be **before today** (the plant's local date).
- When the API rejects the form, show each message **next to the field it's about**, not as one line at the bottom. Keep a general message at the bottom for errors that aren't about a specific field.
- The API must enforce these rules too, not just the browser. Other tools post to it directly.

**Acceptance:** Submitting "fix" or yesterday's date is refused with a clear message beside the field; a valid form still creates the work order.

---

## PM-108 · Feature: filter work orders by technician, including "Unassigned"
**Requested by:** Rosa (shift supervisor)

At the start of each shift I need to see (a) everything assigned to a particular technician and (b) everything nobody owns yet. Please add a **Technician** filter to the work order list with:

- **All technicians** (default)
- **Unassigned**
- each technician by name (inactive technicians too, since they still own old work orders)

It should combine with the existing filters, the count and pages should reflect it, and changing it should go back to page 1. The API should support it as query parameters so the list endpoint can be used from other tools.

**Acceptance:** "Unassigned" + "Open" shows only open work orders with no technician; picking a name shows only theirs.

---

## PM-109 · Dashboard is slow and the page lags after every change
**Reported by:** Rosa (shift supervisor) + Dana (developer)

Rosa: every time I assign, start or complete something, the numbers at the top take a couple of seconds to update, and the page feels stuck.

Dana: in the browser's Network tab, `GET /api/reports/dashboard` takes about 2 seconds every time. Other calls like `/api/work-orders` take well under 100 ms. In Task Manager, the API's memory goes up to a few hundred MB after hitting the dashboard.

**Steps to reproduce**
1. Open the app with the browser dev tools open (F12 → Network).
2. Reload, or change any work order's status, and watch the `dashboard` request.

**Expected:** The dashboard returns in well under half a second with the **same numbers** as now.
**Actual:** About 2 seconds per call and high memory use.

---

## PM-110 · Feature: record machine downtime when completing a work order
**Requested by:** Priya (maintenance manager)

We need to know how long each machine was actually down, not just how long the work order was open.

- When completing a work order, the technician must enter **downtime in minutes** (0 if the machine kept running; maximum 2 weeks). Completing without it should be refused with a clear message.
- Show the downtime on the work order details once it's completed.
- On the **Equipment** page, add a **"Downtime, last 90 days"** column, shown in hours, totalling the downtime of work orders completed in the last 90 days.
- Work orders completed before this change simply have no downtime recorded.
- Some of the team run the app on LocalDB and some on SQLite (see the README). It has to work on both, including a fresh database.

**Acceptance:** Complete a work order with 45 minutes of downtime; it shows on the work order and adds 0.8 h to that machine on the Equipment page. Completing without a value is refused.
