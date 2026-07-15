# Admin Dashboard UI Revamp & Upload Fix Plan

Based on your feedback, I will fix the underlying issue with the file upload and completely overhaul the Admin Dashboard to give it the premium, visually stunning aesthetic that matches the public pages.

## 1. File Upload Fix (400 Bad Request)
**Root Cause**: In `ImageUpload.jsx`, I explicitly set `Content-Type: multipart/form-data` in the Axios request. This is a known issue with Axios; explicitly setting this header strips the "boundary" token that the browser automatically generates. Because the boundary is missing, the backend fails to parse the file, sees `file == null`, and throws a `400 Bad Request` (No file provided).
**Fix**: Remove the explicit `Content-Type` header and let Axios automatically configure the multipart boundary.

## 2. Admin Dashboard UI Revamp
The current admin pages (`AdminCategories`, `AdminEvents`, `AdminUsers`, `AdminBookings`, `AdminDashboard`) are using plain HTML tables and basic styling. I will completely rewrite them to use:
- **Glassmorphic Data Cards**: Replacing standard tables with beautiful, elevated cards or glassmorphic tables featuring subtle background blurs.
- **Gradient Accents & Typography**: Utilizing `Inter` font, soft gray text for secondary info, and vibrant gradient buttons (Indigo to Pink).
- **Interactive Hover States**: Adding micro-animations and hover effects to rows and buttons.
- **Consistent Layout**: Creating a unified `AdminDashboard.module.css` that provides standard tokens for premium layouts across all 5 admin views.

### Files to Revamp:
1. `src/pages/admin/AdminDashboard.module.css` (Centralizing the premium styles)
2. `src/pages/admin/AdminDashboard.jsx` (Overview stats)
3. `src/pages/admin/AdminEvents.jsx` (Premium event list and creation form)
4. `src/pages/admin/AdminCategories.jsx` (Premium category list)
5. `src/pages/admin/AdminBookings.jsx` (Premium booking list with styled status badges)
6. `src/pages/admin/AdminUsers.jsx` (Premium user list)
7. `src/components/ImageUpload.jsx` (Remove the bad header and style the dropzone)

---

> [!IMPORTANT]
> **Approval Required**
> Please review this UI revamp plan. Once approved, I will immediately fix the image upload bug and apply the premium design system across the entire Admin Dashboard!
