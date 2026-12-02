# UI/UX Inspiration & Design Guidelines

> **Project:** Dental Clinic Management System (DCMS)  
> **Note:** All design recommendations below are original syntheses informed by publicly documented UI/UX patterns across Open Dental, CareStack, Curve Dental, `OpenDentist`, and `care_dental_fe`. No proprietary assets or copyrighted designs are copied.

---

## 1. Navigation & Layout Architecture

### 1.1 Lessons from Industry Platforms
- **Avoid Multi-Window Fragmentation (Dentrix pattern):** Jumping between separate pop-up applications for Appointment Book, Chart, and Ledger slows staff down and causes context errors (wrong patient open in billing vs. chart).
- **Adopt Single-Window Contextual Workspace (CareStack / Curve pattern):** Keep a clean left sidebar for global modules and a **sticky Patient Context Banner** whenever viewing a patient—showing Patient Name, Age/DOB, Phone, Medical Alerts (Allergies/Chronic Risk badge in amber/red), and Current Outstanding Balance.

### 1.2 Role-Tailored Dashboards
Each role lands on an action-oriented home view tailored to their daily workflow:
1. **Admin Dashboard:** Clinic-wide KPIs (total/new patients, monthly revenue vs. collected, outstanding balances, doctor utilization bar chart, recent audit events).
2. **Receptionist Dashboard:** Today's queue & schedule timeline, quick "Check-In" / "Confirm" / "Reschedule" actions, new patient registration CTA, and pending arrivals.
3. **Doctor Dashboard:** "My Appointments Today" queue (highlighting Checked-In patients waiting in the chair), quick jump to Patient Clinical Workspace (Medical History → Odontogram → Treatment Plan → Prescription).
4. **Accountant Dashboard:** Unpaid/partially paid invoices queue, daily payment collections breakdown by payment method (Cash, Card, Bank Transfer), and monthly revenue trend chart.

---

## 2. Screen-by-Screen UX Recommendations

### 2.1 Appointment Calendar
- **Visual Time Grid:** Day and Week views with **Doctor columns** (color-coded by doctor or appointment status).
- **Non-Working & Time-Off Shading:** Doctor off-hours and approved `DoctorTimeOff` blocks should render as hatched/greyed-out regions so receptionists never attempt invalid bookings.
- **Status Badges (Accessible Colors + Icons):**
  - `Scheduled` (Slate/Blue outline)
  - `Confirmed` (Teal/Green outline)
  - `CheckedIn` (Amber — patient physically waiting)
  - `Completed` (Solid Green)
  - `Cancelled` (Muted Grey with strikethrough)
  - `NoShow` (Rose/Red badge)
- **Quick-Action Drawer:** Clicking a slot opens a slide-over drawer to search/select patient, select doctor, pick duration (15/30/45/60 min), and show live availability conflicts before submission.

### 2.2 Patient Profile (Tabbed Unified Workspace)
Organize the patient view into clear, zero-reload tabs beneath the persistent Patient Context Header:
1. **Overview & Medical Alerts:** Demographics, emergency contact, chronic diseases, drug allergies (prominent warning strip), blood type.
2. **Dental Chart (Odontogram):** Interactive FDI permanent (`11–48`) / primary (`51–85`) arch view + tooth condition inspector.
3. **Visits & Medical Records:** Chronological timeline of clinical encounters, diagnoses, doctor notes, and X-rays.
4. **Treatment Plans:** Active, Draft, and Completed plans with itemized procedures, tooth numbers, progress bar, and estimated cost.
5. **Prescriptions:** Medication history with quick "Print Prescription" layout.
6. **Billing & Payments:** Patient ledger showing invoices, partial payments, and remaining balance.

### 2.3 Interactive Dental Chart (Odontogram) UX
Research across Open Dental and modern web odontograms (`care_dental_fe`, `OpenDentist`) highlights essential usability conventions:
1. **FDI Numbering & Toggle:** Default to **Permanent Dentition (`11–48`)** arranged anatomically (Upper Right `18→11` | Upper Left `21→28`; Lower Right `48→41` | Lower Left `31→38`) with a toggle for **Primary/Deciduous (`51–85`)** or Mixed Dentition for pediatric patients.
2. **Standard Clinical Color Coding:**
   - **Blue (`#2563EB`):** Existing restorations or completed procedures (historical truth).
   - **Red (`#DC2626`):** Active pathology (caries, fracture, periapical lesion) and **Planned** procedures.
   - **Neutral Grey / Dashed Outline:** Missing, extracted, or congenitally absent teeth (`Missing`, `Extracted`).
   - **Gold / Purple Accent:** Implants, crowns, or root canal indicators.
3. **Accessibility Beyond Color:** Pair colors with **visual patterns/markers** (e.g., `X` overlay for extracted, diagonal hatch for planned caries, vertical root line for endodontics, tooltip text) so color-blind clinicians never misread a chart.
4. **Surface Selector Widget:** Clicking a tooth highlights its 5 clickable surfaces (**Mesial, Distal, Occlusal/Incisal, Buccal/Labial, Lingual/Palatal**) in an enlarged side panel alongside whole-tooth conditions (Impacted, Root Canal, Crown, Implant, Missing).
5. **Dual-Layer Clarity & State Transition:** When a planned (Red) treatment item is marked `Completed`, the odontogram automatically reflects the completed restoration in Blue while preserving the clinical history log.

### 2.4 Financial & Printable Invoice UI
- Clean tabular breakdown: Invoice Number, Issue Date, Patient Details, Line Items (Procedure + Tooth # + Unit Price + Discount + Line Total), Subtotal, Tax/Discount, Total Amount, Paid Amount, **Balance Due**.
- Dedicated **Print View (`@media print` CSS or PDF endpoint)** formatted cleanly for A4/A5 clinic receipts with clinic header, doctor name, and payment receipts.

---

## 3. Information Hierarchy & Accessibility Checklist
- **Clinical Safety First:** Allergies and critical medical conditions (e.g., anticoagulants, diabetes, penicillin allergy) must always remain visible at the top of the clinical screen, never buried inside an accordion.
- **Keyboard & Touch Support:** Odontogram teeth and calendar slots should support keyboard focus (`tabindex`, ARIA labels like `Tooth 36 - Lower Left First Molar`) and large enough hit targets for tablet use chairside.
- **Consistent Feedback:** Non-blocking toast notifications for saves, explicit inline validation errors from backend `ProblemDetails`, and confirmation modals before destructive actions (cancelling appointments, voiding draft invoices).
